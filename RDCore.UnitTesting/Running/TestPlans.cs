using RDCore.SDK.Extensibility.Annotations;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Model.AST;
using RDCore.SDK.Model.AST.Abstract;
using RDCore.SDK.Model.AST.Expressions;
using RDCore.SDK.Model.Errors;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Model.Values;
using RDCore.SDK.Model.Values.Abstract;
using RDCore.SDK.Platform.Protocol;
using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;
using System.Collections.Immutable;

namespace RDCore.UnitTesting.Running;

// what a test module's run does, in order: its ModuleInitialize procedures once, then each test, each of its rows in turn, between the TestInitialize
// and TestCleanup procedures, and its ModuleCleanup procedures once. Several procedures of one role run in the order they are written (RDT00005 reports
// them).
internal sealed record class ModulePlan(string Name, Uri Uri, ImmutableArray<string> ModuleInitialize, ImmutableArray<string> ModuleCleanup,
    ImmutableArray<string> TestInitialize, ImmutableArray<string> TestCleanup, ImmutableArray<TestPlan> Tests);

// a test, and the runs it is: one with no argument, or one for each '@TestCase row. Range is where its procedure's name is.
internal sealed record class TestPlan(string Name, string? Category, bool IsIgnored, ImmutableArray<TestRow> Runs, ExpectedError? Expected)
{
    public SourceRange Range { get; init; }
}

// one run of a test: the arguments of a row, as the host Let-coerces them to the test's parameters, and how a report names it. A row that does not give
// each of its values as a literal, or that an annotation which is not valid is for, is not run: Problem says why.
internal sealed record class TestRow(int? Row, string DisplayName, ImmutableArray<RunValue> Arguments, string? Problem = null);

// the run-time error a test passes by raising ('@ExpectedError): its number, or null when the annotation's argument is not one the extension can read
// alone, such as a constant of the project. Text is the argument as it is written.
internal sealed record class ExpectedError(int? Number, string Text);

internal static class TestPlans
{
    // the run of each test module of the discovered modules: a module with tests that '@TestModule does not mark is not one (RDT00004 reports it).
    public static IEnumerable<ModulePlan> Of(IEnumerable<DiscoveredModule> modules)
        => modules.Where(module => module.IsTestModule && module.Tests.Any()).Select(Of);

    public static ModulePlan Of(DiscoveredModule module)
    {
        ImmutableArray<string> Named(string role)
            => [.. module.Procedures.Where(procedure => procedure.InEffect(role) is not null).Select(procedure => procedure.Procedure.Name)];

        // a '@TestModule that is not valid fails each test of its module, rather than leaving them out of the run.
        var problem = ProblemOf(module.TestModule!);
        return new ModulePlan(module.Name, module.Uri, Named(TestAnnotations.ModuleInitialize), Named(TestAnnotations.ModuleCleanup),
            Named(TestAnnotations.TestInitialize), Named(TestAnnotations.TestCleanup), [.. module.Tests.Select(test => Of(test, problem))]);
    }

    // an annotation that says what a test's outcome is ('@TestModule, '@TestMethod, '@TestCase, '@ExpectedError) and is not valid is not read: the runs it
    // is for do not happen, and each fails saying why. One that is not valid of the others ('@IgnoreTest, the setups and cleanups) has no effect.
    private static TestPlan Of(DiscoveredProcedure test, string? moduleProblem)
    {
        var name = test.Procedure.Name;
        var method = test.Written(TestAnnotations.TestMethod)!;
        var category = method.IsValid ? method.ArgumentOf("Category")?.Text : null;
        var error = test.Written(TestAnnotations.ExpectedError);
        var problem = moduleProblem ?? ProblemOf(method) ?? (error is null ? null : ProblemOf(error));
        var rows = test.Rows.ToArray();
        ImmutableArray<TestRow> runs = rows.Length == 0
            ? [new TestRow(null, name, [], problem)]
            : [.. rows.Select((row, index) => RowOf(name, index, row, problem))];
        var expected = error is { IsValid: true } ? ExpectedOf(error) : null;
        return new TestPlan(name, category, test.InEffect(TestAnnotations.IgnoreTest) is not null, runs, expected) { Range = test.Range };
    }

    private static TestRow RowOf(string test, int index, BoundAnnotation row, string? problem)
    {
        var display = $"{test}({string.Join(", ", row.Arguments.Select(argument => Written(argument.Node)))})";
        if ((problem ?? ProblemOf(row)) is { } why)
        {
            return new TestRow(index, display, [], why);
        }

        // a value left out between two others ('@TestCase 1, , 3) is not a value a run can pass.
        var values = row.ArgumentsOf("Values").Select(argument => argument.IsLeftOut ? null : argument.Value.ToRunValue()).ToArray();
        return values.Any(value => value is null)
            ? new TestRow(index, display, [], UnitTestingResources.Run_RowValueNotALiteral)
            : new TestRow(index, display, [.. values!]);
    }

    // why an annotation cannot be read; null for a valid one. Text left over after it comes first: the annotation then has no effect, and the platform
    // says nothing else of it. Else its first error.
    private static string? ProblemOf(BoundAnnotation annotation)
    {
        if (annotation.Errors.OrderByDescending(error => error.Kind is AnnotationArgumentMismatchKind.LeftoverText).FirstOrDefault() is not { } error)
        {
            return null;
        }

        var name = annotation.Annotation.Name;
        return error.Kind switch
        {
            AnnotationArgumentMismatchKind.LeftoverText
                => string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_TextAfterAnnotation, name),
            AnnotationArgumentMismatchKind.Missing
                => string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_AnnotationArgumentMissing, name),
            _ when annotation.Annotation.IsNamed(TestAnnotations.TestCase) => UnitTestingResources.Run_RowValueNotALiteral,
            _ => string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_AnnotationArgumentOfTheWrongKind, name,
                Written(error.Argument!.Node)),
        };
    }

    // the SDK reads the number of a numeric literal or a run-time error's code. Any other constant expression is read by NumberOf.
    private static ExpectedError ExpectedOf(BoundAnnotation annotation)
    {
        var argument = annotation.ArgumentOf("Error")!;
        var number = argument.ErrorNumber ?? (argument.Node is ExpressionNode expression ? NumberOf(expression) : null);
        return new ExpectedError(number, Written(argument.Node));
    }

    // the error's number: a VBR code's digits, a numeric literal, or a sum or difference of those and vbObjectError. A name the extension cannot resolve
    // alone (a constant of the project) is null.
    private static int? NumberOf(ExpressionNode argument)
    {
        double? Of(ExpressionNode expression) => expression switch
        {
            LiteralExpressionNode { StaticValue: VBNumericTypedValue number } => number.AsDouble,
            SimpleNameExpressionNode { IdentifierName: var name } when string.Equals(name, "vbObjectError", StringComparison.OrdinalIgnoreCase)
                => VBApplicationErrorInfo.VbObjectError,
            SimpleNameExpressionNode { IdentifierName: var name } when RDCoreDiagnosticCode.TryParse(name.ToUpperInvariant(), out var code)
                && code.Prefix == RDCoreDiagnosticCode.RuntimePrefix => code.Number,
            VBUnaryOperatorExpressionNode { Token: "-", Children: [ExpressionNode operand] } => -Of(operand),
            VBBinaryOperatorExpressionNode { Token: "+" } sum => Of(sum.Left) + Of(sum.Right),
            VBBinaryOperatorExpressionNode { Token: "-" } difference => Of(difference.Left) - Of(difference.Right),
            _ => null,
        };

        return Of(argument) is { } number && number == Math.Floor(number) && number is >= int.MinValue and <= int.MaxValue ? (int)number : null;
    }

    // an annotation's argument as the code writes it, for a report that names it.
    private static string Written(SyntaxNode argument) => argument is ExpressionNode expression ? ExpressionWriter.Write(expression) ?? "?" : "?";
}

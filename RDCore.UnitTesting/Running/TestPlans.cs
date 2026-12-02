using RDCore.SDK.Model.AST.Abstract;
using RDCore.SDK.Model.AST.Expressions;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Model.Values;
using RDCore.SDK.Model.Values.Abstract;
using RDCore.SDK.Platform.Protocol;
using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;
using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;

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
// each of its values as a literal is not run: Problem says why.
internal sealed record class TestRow(int? Row, string DisplayName, ImmutableArray<RunValue> Arguments, string? Problem = null);

// the run-time error a test passes by raising ('@ExpectedError): its number, or null when the annotation's argument is not one the extension can read
// alone, such as a constant of the project. Text is the argument as it is written.
internal sealed record class ExpectedError(int? Number, string Text);

internal static partial class TestPlans
{
    // vbObjectError, the base of the errors a project raises itself (MS-VBAL §6.1.2.4.1.7).
    private const int VbObjectError = -2147221504;

    // the run of each test module of the discovered modules: a module with tests that '@TestModule does not mark is not one (RDT00004 reports it).
    public static IEnumerable<ModulePlan> Of(IEnumerable<DiscoveredModule> modules)
        => modules.Where(module => module.IsTestModule && module.Tests.Any()).Select(Of);

    public static ModulePlan Of(DiscoveredModule module)
    {
        ImmutableArray<string> Named(string role)
            => [.. module.Procedures.Where(procedure => procedure.Annotation(role) is not null).Select(procedure => procedure.Procedure.Name)];

        return new ModulePlan(module.Name, module.Uri, Named(TestAnnotations.ModuleInitialize), Named(TestAnnotations.ModuleCleanup),
            Named(TestAnnotations.TestInitialize), Named(TestAnnotations.TestCleanup), [.. module.Tests.Select(Of)]);
    }

    private static TestPlan Of(DiscoveredProcedure test)
    {
        var name = test.Procedure.Name;
        var category = test.Annotation(TestAnnotations.TestMethod)?.Children is [LiteralExpressionNode { StaticValue: var value }, ..]
            ? value.ToRunValue()?.Value
            : null;
        var rows = test.Rows.ToArray();
        ImmutableArray<TestRow> runs = rows.Length == 0
            ? [new TestRow(null, name, [])]
            : [.. rows.Select((row, index) => RowOf(name, index, row))];
        var expected = test.Annotation(TestAnnotations.ExpectedError) is { } annotation ? ExpectedOf(annotation) : null;
        return new TestPlan(name, category, test.Annotation(TestAnnotations.IgnoreTest) is not null, runs, expected) { Range = test.Range };
    }

    private static TestRow RowOf(string test, int index, AnnotationTriviaNode row)
    {
        var values = row.Children.Select(ValueOf).ToArray();
        var display = $"{test}({string.Join(", ", values.Select(value => value is null ? "?" : Spell(value)))})";
        return values.Any(value => value is null)
            ? new TestRow(index, display, [], UnitTestingResources.Run_RowValueNotALiteral)
            : new TestRow(index, display, [.. values!]);
    }

    // a row's value: a literal, or a negated numeric literal; null for anything else, which the annotation's Literal kind does not allow.
    private static RunValue? ValueOf(SyntaxNode argument) => argument switch
    {
        LiteralExpressionNode literal => literal.StaticValue.ToRunValue(),
        VBUnaryOperatorExpressionNode { Token: "-", Children: [LiteralExpressionNode { StaticValue: VBNumericTypedValue } literal] }
            when literal.StaticValue.ToRunValue() is { Value: { } text } value => value with { Value = text.StartsWith('-') ? text[1..] : "-" + text },
        _ => null,
    };

    // how a report shows a row's value, as RD-VBA code writes it.
    private static string Spell(RunValue value) => value.TypeName switch
    {
        "String" => $"\"{value.Value?.Replace("\"", "\"\"", StringComparison.Ordinal)}\"",
        "Date" => $"#{value.Value}#",
        "Empty" or "Null" => value.TypeName,
        _ => value.Value ?? value.TypeName,
    };

    private static ExpectedError ExpectedOf(AnnotationTriviaNode annotation)
    {
        var text = string.Join(" ", annotation.Children.Select(Spell));
        return new ExpectedError(annotation.Children is [ExpressionNode argument] ? NumberOf(argument) : null, text);
    }

    // the error's number: a VBR code's digits, a numeric literal, or a sum or difference of those and vbObjectError. A name the extension cannot resolve
    // alone (a constant of the project) is null.
    private static int? NumberOf(ExpressionNode argument)
    {
        double? Of(ExpressionNode expression) => expression switch
        {
            LiteralExpressionNode { StaticValue: VBNumericTypedValue number } => number.AsDouble,
            SimpleNameExpressionNode { IdentifierName: var name } when string.Equals(name, "vbObjectError", StringComparison.OrdinalIgnoreCase)
                => VbObjectError,
            SimpleNameExpressionNode { IdentifierName: var name } when RuntimeErrorCode().Match(name) is { Success: true } code
                => int.Parse(code.Groups["digits"].Value, CultureInfo.InvariantCulture),
            VBUnaryOperatorExpressionNode { Token: "-", Children: [ExpressionNode operand] } => -Of(operand),
            VBBinaryOperatorExpressionNode { Token: "+" } sum => Of(sum.Left) + Of(sum.Right),
            VBBinaryOperatorExpressionNode { Token: "-" } difference => Of(difference.Left) - Of(difference.Right),
            _ => null,
        };

        return Of(argument) is { } number && number == Math.Floor(number) && number is >= int.MinValue and <= int.MaxValue ? (int)number : null;
    }

    // an argument as the annotation writes it, for a report that names it.
    private static string Spell(SyntaxNode argument) => argument switch
    {
        LiteralExpressionNode literal => literal.Spelling ?? (literal.StaticValue.ToRunValue() is { } value ? Spell(value) : "?"),
        SimpleNameExpressionNode name => name.IdentifierName,
        VBUnaryOperatorExpressionNode { Token: var token, Children: [var operand] } => token + Spell(operand),
        VBBinaryOperatorExpressionNode binary => $"{Spell(binary.Left)} {binary.Token} {Spell(binary.Right)}",
        _ => "?",
    };

    [GeneratedRegex("^VBR(?<digits>[0-9]{5})$", RegexOptions.IgnoreCase)]
    private static partial Regex RuntimeErrorCode();
}

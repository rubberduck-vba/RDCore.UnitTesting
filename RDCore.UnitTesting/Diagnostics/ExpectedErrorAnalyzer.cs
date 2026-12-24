using OmniSharp.Extensions.LanguageServer.Protocol.Models;
using RDCore.SDK.Extensibility.Annotations;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Model.AST.Abstract;
using RDCore.SDK.Model.AST.Expressions;
using RDCore.SDK.Model.AST.Statements;
using RDCore.SDK.Model.Values.Abstract;
using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;
using System.Text.RegularExpressions;

namespace RDCore.UnitTesting.Diagnostics;

// what keeps an '@ExpectedError from meaning what it says:
//  - RDT00006: it annotates a procedure that is not a test, which never runs as one.
//  - RDT00007: its argument is a name written as a diagnostic code (a first-party prefix and digits, or any three letters and five digits) that is not a
//    run-time error's: VBR and five digits. Which VBR codes exist is the platform's to say: only the shape is read here.
//  - RDT00008 (a fact): the test has its own On Error GoTo <label> or On Error Resume Next, which handles the error before the test's run sees it. On Error
//    GoTo 0 and On Error GoTo -1 handle nothing.
internal sealed partial class ExpectedErrorAnalyzer : IModuleAnalyzer
{
    public IReadOnlyList<RDCoreDiagnosticCode> Codes =>
        [TestDiagnostics.ExpectedErrorNotOnATest, TestDiagnostics.ExpectedErrorNotARuntimeErrorCode, TestDiagnostics.ExpectedErrorHandled];

    public IEnumerable<AnalyzerFinding> Analyze(ModuleAnalysisContext context)
    {
        foreach (var procedure in TestDiscovery.Of(context).SelectMany(module => module.Procedures))
        {
            // one with text left over after it has no effect, and nothing else is said of it.
            if (procedure.Written(TestAnnotations.ExpectedError) is not { } expected
                || expected.Errors.Any(error => error.Kind is AnnotationArgumentMismatchKind.LeftoverText))
            {
                continue;
            }

            if (!procedure.IsTest)
            {
                yield return new AnalyzerFinding(TestDiagnostics.ExpectedErrorNotOnATest, expected.Annotation.SourceLocation.Range, DiagnosticSeverity.Warning,
                    AnalyzerMessages.Format(UnitTestingResources.ExpectedErrorNotOnATest_Message, procedure.Procedure.Name));
            }

            if (expected.IsValid && expected.ArgumentOf("Error")?.Node is SimpleNameExpressionNode name && IsNotARuntimeErrorCode(name.IdentifierName))
            {
                yield return new AnalyzerFinding(TestDiagnostics.ExpectedErrorNotARuntimeErrorCode, name.SourceLocation.Range, DiagnosticSeverity.Warning,
                    AnalyzerMessages.Format(UnitTestingResources.ExpectedErrorNotARuntimeErrorCode_Message, name.IdentifierName));
            }

            if (procedure.IsTest)
            {
                foreach (var handler in procedure.Procedure.Descendants().Where(Handles))
                {
                    yield return new AnalyzerFinding(TestDiagnostics.ExpectedErrorHandled, handler.SourceLocation.Range, DiagnosticSeverity.Hint,
                        AnalyzerMessages.Format(UnitTestingResources.ExpectedErrorHandled_Message, procedure.Procedure.Name));
                }
            }
        }
    }

    // a name written as a diagnostic code, as RD-VBA compares names, whatever their case.
    private static bool IsNotARuntimeErrorCode(string name)
    {
        if (CodeShape().Match(name) is not { Success: true } code)
        {
            return false;
        }

        var prefix = code.Groups["prefix"].Value.ToUpperInvariant();
        var digits = code.Groups["digits"].Value;
        var isACode = RDCoreDiagnosticCode.FirstPartyPrefixes.Contains(prefix) || digits.Length == 5;
        return isACode && !(prefix == RDCoreDiagnosticCode.RuntimePrefix && digits.Length == 5);
    }

    private static bool Handles(SyntaxNode statement) => statement switch
    {
        OnErrorResumeStatementNode => true,
        OnErrorGoToStatementNode goTo => !IsReset(goTo.LabelExpression),
        _ => false,
    };

    // On Error GoTo 0 turns the procedure's handling off, and On Error GoTo -1 clears the error: neither is a label.
    private static bool IsReset(ExpressionNode label) => label switch
    {
        LiteralExpressionNode { StaticValue: VBNumericTypedValue number } => number.AsDouble is 0 or -1,
        VBUnaryOperatorExpressionNode { Token: "-", Children: [LiteralExpressionNode { StaticValue: VBNumericTypedValue one }] } => one.AsDouble is 1,
        _ => false,
    };

    [GeneratedRegex("^(?<prefix>[A-Za-z]{3})(?<digits>[0-9]+)$")]
    private static partial Regex CodeShape();
}

using OmniSharp.Extensions.LanguageServer.Protocol.Models;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Model;
using RDCore.SDK.Model.AST.Declarations;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Server.ProtocolExtensions;
using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;

namespace RDCore.UnitTesting.Diagnostics;

// what keeps a procedure of a test module from running as its annotations say:
//  - RDT00001: a test, or a setup or cleanup procedure, that is a Function or a Property. Only a Sub runs as one.
//  - RDT00002: a test with a required parameter and no '@TestCase row to take it from. A test whose parameters are all Optional, or a ParamArray, runs
//    with none.
//  - RDT00003: a row that gives fewer values than the test's required parameters, or more than its parameters, where none is a ParamArray. The values'
//    types are not read: a value that does not fit its parameter's type is the row's run-time error.
//  - RDT00009: a test, or a setup or cleanup procedure, that is Private or Friend. A run calls it as an entry point, and runs only a Public one; one
//    with no access keyword is Public (MS-VBAL 5.3.1.1). The fix writes Public in place of the keyword.
internal sealed class TestShapeAnalyzer : IModuleAnalyzer
{
    public IReadOnlyList<RDCoreDiagnosticCode> Codes =>
        [TestDiagnostics.TestIsNotASub, TestDiagnostics.TestParametersWithoutRows, TestDiagnostics.TestCaseArity, TestDiagnostics.TestIsNotPublic];

    public IEnumerable<AnalyzerFinding> Analyze(ModuleAnalysisContext context)
    {
        foreach (var procedure in TestDiscovery.Of(context).SelectMany(module => module.Procedures))
        {
            if (procedure.Procedure.MemberKind is not MemberKind.Procedure && procedure.RoleAnnotations.FirstOrDefault() is { } role)
            {
                yield return new AnalyzerFinding(TestDiagnostics.TestIsNotASub, procedure.Range, DiagnosticSeverity.Warning,
                    AnalyzerMessages.Format(UnitTestingResources.TestIsNotASub_Message, procedure.Procedure.Name, role.Annotation.Name));
            }

            if (procedure.Procedure.AccessModifier is AccessModifier.Private or AccessModifier.Friend
                && procedure.RoleAnnotations.FirstOrDefault() is { } runs)
            {
                yield return NotPublic(procedure.Procedure, procedure.Range, runs.Annotation.Name);
            }

            if (!procedure.IsTest)
            {
                continue;
            }

            var parameters = procedure.Parameters.ToArray();
            var required = parameters.Count(parameter => !parameter.IsOptional && !parameter.IsParamArray);
            int? most = parameters.Any(parameter => parameter.IsParamArray) ? null : parameters.Length;
            var rows = procedure.Rows.ToArray();
            if (rows.Length == 0 && required > 0)
            {
                yield return new AnalyzerFinding(TestDiagnostics.TestParametersWithoutRows, procedure.Range, DiagnosticSeverity.Warning,
                    AnalyzerMessages.Format(UnitTestingResources.TestParametersWithoutRows_Message, procedure.Procedure.Name));
            }

            // a row that is not valid gives no values to count.
            foreach (var row in rows.Where(row => row.IsValid))
            {
                var given = row.ArgumentsOf("Values").Length;
                var message = given < required
                    ? AnalyzerMessages.Format(UnitTestingResources.TestCaseArity_TooFew, procedure.Procedure.Name, required, given)
                    : given > most
                        ? AnalyzerMessages.Format(UnitTestingResources.TestCaseArity_TooMany, procedure.Procedure.Name, most, given)
                        : null;
                if (message is not null)
                {
                    yield return new AnalyzerFinding(TestDiagnostics.TestCaseArity, row.Annotation.SourceLocation.Range, DiagnosticSeverity.Warning, message);
                }
            }
        }
    }

    // the declaration starts with its access keyword, which the fix makes Public: no call of it in its module changes.
    private static AnalyzerFinding NotPublic(MemberDeclarationNode procedure, SourceRange range, string role)
    {
        var keyword = procedure.AccessModifier.ToString();
        var start = procedure.SourceLocation.Range.Start;
        var keywordRange = new SourceRange(start, new SourcePosition(start.Line, start.Character + keyword.Length));
        var fix = new EditFix
        {
            Title = AnalyzerMessages.Format(UnitTestingResources.TestIsNotPublic_Fix, procedure.Name),
            Edits = [new TextEdit { Range = keywordRange.ToLsp(), NewText = Tokens.Public }],
        };
        return new AnalyzerFinding(TestDiagnostics.TestIsNotPublic, range, DiagnosticSeverity.Warning,
            AnalyzerMessages.Format(UnitTestingResources.TestIsNotPublic_Message, procedure.Name, keyword, role))
        {
            Fixes = new DiagnosticFixes { Edits = [fix] },
        };
    }
}

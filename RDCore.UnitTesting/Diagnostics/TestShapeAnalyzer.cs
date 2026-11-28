using OmniSharp.Extensions.LanguageServer.Protocol.Models;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Model.AST.Declarations;
using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;

namespace RDCore.UnitTesting.Diagnostics;

// what keeps a procedure of a test module from running as its annotations say:
//  - RDT00001: a test, or a setup or cleanup procedure, that is a Function or a Property. Only a Sub runs as one.
//  - RDT00002: a test with a required parameter and no '@TestCase row to take it from. A test whose parameters are all Optional, or a ParamArray, runs
//    with none.
//  - RDT00003: a row that gives fewer values than the test's required parameters, or more than its parameters, where none is a ParamArray. The values'
//    types are not read: a value that does not fit its parameter's type is the row's run-time error.
internal sealed class TestShapeAnalyzer : IModuleAnalyzer
{
    public IReadOnlyList<RDCoreDiagnosticCode> Codes =>
        [TestDiagnostics.TestIsNotASub, TestDiagnostics.TestParametersWithoutRows, TestDiagnostics.TestCaseArity];

    public IEnumerable<AnalyzerFinding> Analyze(ModuleAnalysisContext context)
    {
        foreach (var procedure in TestDiscovery.Of(context).SelectMany(module => module.Procedures))
        {
            if (procedure.Procedure.MemberKind is not MemberKind.Procedure && procedure.RoleAnnotations.FirstOrDefault() is { } role)
            {
                yield return new AnalyzerFinding(TestDiagnostics.TestIsNotASub, procedure.Range, DiagnosticSeverity.Warning,
                    AnalyzerMessages.Format(UnitTestingResources.TestIsNotASub_Message, procedure.Procedure.Name, role.Name));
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

            foreach (var row in rows)
            {
                var given = row.Children.Length;
                var message = given < required
                    ? AnalyzerMessages.Format(UnitTestingResources.TestCaseArity_TooFew, procedure.Procedure.Name, required, given)
                    : given > most
                        ? AnalyzerMessages.Format(UnitTestingResources.TestCaseArity_TooMany, procedure.Procedure.Name, most, given)
                        : null;
                if (message is not null)
                {
                    yield return new AnalyzerFinding(TestDiagnostics.TestCaseArity, row.SourceLocation.Range, DiagnosticSeverity.Warning, message);
                }
            }
        }
    }
}

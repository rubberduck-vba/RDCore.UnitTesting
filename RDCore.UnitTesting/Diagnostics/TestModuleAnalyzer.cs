using OmniSharp.Extensions.LanguageServer.Protocol.Models;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Model.AST.Abstract;
using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;

namespace RDCore.UnitTesting.Diagnostics;

// what a module says of the tests it holds:
//  - RDT00004: a test, or a setup or cleanup procedure, in a module with no '@TestModule, which is never run. Reported at the procedure's first such
//    annotation.
//  - RDT00005: two or more procedures of a module with the same setup or cleanup annotation, each of which is reported. A module runs one of each.
internal sealed class TestModuleAnalyzer : IModuleAnalyzer
{
    private static readonly string[] Setups =
        [TestAnnotations.ModuleInitialize, TestAnnotations.ModuleCleanup, TestAnnotations.TestInitialize, TestAnnotations.TestCleanup];

    public IReadOnlyList<RDCoreDiagnosticCode> Codes => [TestDiagnostics.TestOutsideTestModule, TestDiagnostics.SeveralSetupProcedures];

    public IEnumerable<AnalyzerFinding> Analyze(ModuleAnalysisContext context)
    {
        foreach (var module in TestDiscovery.Of(context))
        {
            if (!module.IsTestModule)
            {
                foreach (var procedure in module.Procedures)
                {
                    if (procedure.RoleAnnotations.FirstOrDefault() is { } role)
                    {
                        yield return new AnalyzerFinding(TestDiagnostics.TestOutsideTestModule, role.Annotation.SourceLocation.Range, DiagnosticSeverity.Warning,
                            AnalyzerMessages.Format(UnitTestingResources.TestOutsideTestModule_Message, procedure.Procedure.Name));
                    }
                }
            }

            foreach (var setup in Setups)
            {
                var annotations = module.Procedures.Select(procedure => procedure.InEffect(setup)?.Annotation).OfType<AnnotationTriviaNode>().ToArray();
                if (annotations.Length < 2)
                {
                    continue;
                }

                foreach (var annotation in annotations)
                {
                    yield return new AnalyzerFinding(TestDiagnostics.SeveralSetupProcedures, annotation.SourceLocation.Range, DiagnosticSeverity.Warning,
                        AnalyzerMessages.Format(UnitTestingResources.SeveralSetupProcedures_Message, module.Name, annotations.Length, setup));
                }
            }
        }
    }
}

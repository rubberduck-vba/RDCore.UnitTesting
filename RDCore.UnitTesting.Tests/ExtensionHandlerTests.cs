using Microsoft.Extensions.Logging.Abstractions;
using RDCore.SDK.Client;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Model.AST.Declarations;
using RDCore.SDK.Platform.Protocol;
using RDCore.UnitTesting.Diagnostics;
using RDCore.UnitTesting.Protocol;
using static RDCore.UnitTesting.Tests.TestModules;

namespace RDCore.UnitTesting.Tests;

// the extension as the language server asks it: its handler answers rdcore/diagnostics/document with the findings of every analyzer of the extension, each
// linked to its page.
[TestClass]
public sealed class ExtensionHandlerTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task TheHandler_ReportsTheFindingsOfEveryAnalyzer_EachLinkedToItsPage()
    {
        // no '@TestModule (RDT00004); a Function test (RDT00001); '@ExpectedError on a setup (RDT00006).
        var module = new TestModules()
            .Annotate(TestAnnotations.TestMethod).Procedure("Adds", MemberKind.Function)
            .Annotate(TestAnnotations.TestInitialize).Annotate(TestAnnotations.ExpectedError, Number(13)).Procedure("Setup");
        var handler = new AnalyzerDiagnosticsHandler(UnitTestingExtensionApp.Diagnostics, UnitTestingExtensionApp.Analyzers,
            NullLogger<AnalyzerDiagnosticsHandler>.Instance);

        var payload = new DiagnoseDocumentPayload(TestModules.File, 1, module.Parse);

        var result = await handler.Handle(new DiagnoseDocumentParams { Json = PlatformJson.Serialize(payload) }, TestContext.CancellationToken);

        CollectionAssert.AreEquivalent(
            new[]
            {
                TestDiagnostics.TestIsNotASub.ToString(), TestDiagnostics.TestOutsideTestModule.ToString(), TestDiagnostics.TestOutsideTestModule.ToString(),
                TestDiagnostics.ExpectedErrorNotOnATest.ToString(),
            },
            result.Diagnostics.Select(diagnostic => diagnostic.Code?.String).ToArray());
        foreach (var diagnostic in result.Diagnostics)
        {
            Assert.AreEqual(new Uri($"{TestDiagnostics.HelpBaseUri}/{diagnostic.Code?.String?.ToLowerInvariant()}.html"), diagnostic.CodeDescription?.Href);
        }
    }
}

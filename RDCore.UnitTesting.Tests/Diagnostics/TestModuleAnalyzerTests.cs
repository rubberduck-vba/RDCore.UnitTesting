using RDCore.SDK.Model.AST.Declarations;
using RDCore.UnitTesting.Diagnostics;
using RDCore.UnitTesting.Protocol;
using static RDCore.UnitTesting.Tests.TestModules;

namespace RDCore.UnitTesting.Tests.Diagnostics;

// what a module says of the tests it holds: a test or a setup procedure in a module with no '@TestModule (RDT00004), and two procedures of a module with
// the same setup or cleanup annotation (RDT00005).
[TestClass]
public sealed class TestModuleAnalyzerTests
{
    private static readonly TestModuleAnalyzer Analyzer = new();

    private static readonly string Outside = TestDiagnostics.TestOutsideTestModule.ToString();
    private static readonly string Several = TestDiagnostics.SeveralSetupProcedures.ToString();

    // no '@TestModule: the test's annotation on line 0, the setup's on line 3; a procedure with '@IgnoreTest alone has no part in a run.
    [TestMethod]
    public void ATestAndASetup_InAModuleWithNoTestModule_AreReportedAtTheirAnnotation()
    {
        var module = new TestModules()
            .Annotate(TestAnnotations.TestMethod).Procedure("Adds")
            .Annotate(TestAnnotations.TestInitialize).Procedure("Setup")
            .Annotate(TestAnnotations.IgnoreTest).Procedure("Helper");

        CollectionAssert.AreEqual(new[] { (Outside, 0), (Outside, 3) }, Findings(Analyzer, module));
    }

    // a class module, a form's and a document module are never test modules, where the platform reports a test annotation as written out of place: they
    // are not read as modules of tests. A form's module has a designer; the language server says what a class or a document module is.
    [TestMethod]
    [DataRow("a form", null)]
    [DataRow("a class module", ModuleType.ClassModule)]
    [DataRow("a document module", ModuleType.DocumentModule)]
    public void ATestInAModuleThatIsNotAStandardModule_IsNotReported(string module, ModuleType? kind)
    {
        var tests = new TestModules { IsForm = kind is null, Kind = kind }.Annotate(TestAnnotations.TestMethod).Procedure("Adds");

        Assert.IsEmpty(Findings(Analyzer, tests), module);
    }

    [TestMethod]
    public void ATest_InATestModule_IsNotReported()
    {
        var module = new TestModules().Annotate(TestAnnotations.TestModule).Blank().Annotate(TestAnnotations.TestMethod).Procedure("Adds");

        Assert.IsEmpty(Findings(Analyzer, module));
    }

    // '@ModuleInitialize on lines 2 and 5, '@TestCleanup on lines 8 and 11: each one is reported.
    [TestMethod]
    [DataRow(TestAnnotations.ModuleInitialize)]
    [DataRow(TestAnnotations.ModuleCleanup)]
    [DataRow(TestAnnotations.TestInitialize)]
    [DataRow(TestAnnotations.TestCleanup)]
    public void TwoProceduresWithTheSameSetupAnnotation_AreEachReported(string setup)
    {
        var module = new TestModules().Annotate(TestAnnotations.TestModule).Blank()
            .Annotate(setup).Procedure("First")
            .Annotate(setup).Procedure("Second");

        CollectionAssert.AreEqual(new[] { (Several, 2), (Several, 5) }, Findings(Analyzer, module));
    }

    [TestMethod]
    public void OneProcedureOfEachSetupAnnotation_IsNotReported()
    {
        var module = new TestModules().Annotate(TestAnnotations.TestModule).Blank()
            .Annotate(TestAnnotations.ModuleInitialize).Procedure("OpenModule")
            .Annotate(TestAnnotations.ModuleCleanup).Procedure("CloseModule")
            .Annotate(TestAnnotations.TestInitialize).Procedure("OpenTest")
            .Annotate(TestAnnotations.TestCleanup).Procedure("CloseTest");

        Assert.IsEmpty(Findings(Analyzer, module));
    }
}

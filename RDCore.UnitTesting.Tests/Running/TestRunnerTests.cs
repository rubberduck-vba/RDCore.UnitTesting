using RDCore.SDK.Model.AST;
using RDCore.SDK.Model.AST.Abstract;
using RDCore.SDK.Model.AST.Expressions;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Platform.Components;
using RDCore.SDK.Platform.Protocol;
using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;
using RDCore.UnitTesting.Running;
using RDCore.UnitTesting.Runtime;
using static RDCore.UnitTesting.Tests.Running.ScriptedSessions;
using static RDCore.UnitTesting.Tests.TestModules;

namespace RDCore.UnitTesting.Tests.Running;

/// <summary>
/// The runner runs a test module's procedures in the order the author set, and reads each test's outcome from what its run answered: what it raised, and
/// what its Asserts reported. The session is scripted; the module is read by the extension's discovery from its annotations.
/// </summary>
[TestClass]
public sealed class TestRunnerTests
{
    private static readonly Uri Project = new("file:///c:/tests/Tests.rdproj");

    // a test module with each setup and cleanup procedure, and the tests given.
    private static TestModules Module(params string[] tests)
    {
        var module = new TestModules().Annotate(TestAnnotations.TestModule).Blank()
            .Annotate(TestAnnotations.ModuleInitialize).Procedure("ModuleInitialize")
            .Annotate(TestAnnotations.ModuleCleanup).Procedure("ModuleCleanup")
            .Annotate(TestAnnotations.TestInitialize).Procedure("TestInitialize")
            .Annotate(TestAnnotations.TestCleanup).Procedure("TestCleanup");
        foreach (var test in tests)
        {
            module.Annotate(TestAnnotations.TestMethod).Procedure(test);
        }

        return module;
    }

    private static ModulePlan PlanOf(TestModules module)
        => TestPlans.Of(TestDiscovery.Read(TestModules.File, "MathTests", module.Parse) ?? throw new AssertFailedException("no test module was read"));

    private static async Task<TestRunResult[]> RunAsync(ScriptedSessions sessions, TestModules module)
        => [.. (await new TestRunner(sessions).RunAsync([new TestProject(Project, [PlanOf(module)])], CancellationToken.None)).Single().Tests];

    [TestMethod]
    public async Task TheModule_IsInitializedOnce_AndEachTestRunsBetweenTheTestSetupAndCleanup_ThenTheModuleIsCleanedUpOnce()
    {
        var sessions = new ScriptedSessions();

        await RunAsync(sessions, Module("First", "Second"));

        CollectionAssert.AreEqual(new[]
        {
            "ModuleInitialize",
            "TestInitialize", "First", "TestCleanup",
            "TestInitialize", "Second", "TestCleanup",
            "ModuleCleanup",
        }, sessions.Calls);
    }

    [TestMethod]
    public async Task AnErrorInATest_EndsOnlyThatTest_AndTheNextTestRunsInTheSameSessionAfterTheCleanup()
    {
        var sessions = new ScriptedSessions().Answer("First", Error(5, line: 12, module: "Calculator"));

        var results = await RunAsync(sessions, Module("First", "Second"));

        Assert.AreEqual(TestOutcome.Failed, results[0].Outcome);
        Assert.AreEqual(FailureKind.Error, results[0].Failure);
        Assert.AreEqual(5, results[0].ErrorNumber);
        Assert.AreEqual(("Calculator", 12), (results[0].LineModule, results[0].Line), "where the error was raised, in a module the test called");
        Assert.AreEqual(TestOutcome.Passed, results[1].Outcome);
        CollectionAssert.AreEqual(new[]
        {
            "ModuleInitialize", "TestInitialize", "First", "TestCleanup", "TestInitialize", "Second", "TestCleanup", "ModuleCleanup",
        }, sessions.Calls, "the module is not initialized again: its state is as the test left it");
        Assert.AreEqual(1, sessions.Opened);
    }

    [TestMethod]
    public async Task ATestThatEndsTheProgram_Fails_AndTheModuleIsInitializedAgainBeforeTheNextTest()
    {
        var sessions = new ScriptedSessions().Answer("First", Ended());

        var results = await RunAsync(sessions, Module("First", "Second"));

        Assert.AreEqual(TestOutcome.Failed, results[0].Outcome);
        Assert.AreEqual(TestOutcome.Passed, results[1].Outcome);
        CollectionAssert.AreEqual(new[]
        {
            "ModuleInitialize", "TestInitialize", "First", "TestCleanup",
            "ModuleInitialize", "TestInitialize", "Second", "TestCleanup",
            "ModuleCleanup",
        }, sessions.Calls);
    }

    [TestMethod]
    public async Task EachRow_IsARunOfItsOwn_WithItsValuesInOrder()
    {
        var module = Module().Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.TestCase, Number(1), Text("one"))
            .Annotate(TestAnnotations.TestCase, Number(-2), Text("minus two")).Procedure("Names", parameters: [Parameter("n"), Parameter("name")]);
        var sessions = new ScriptedSessions();

        var results = await RunAsync(sessions, module);

        CollectionAssert.AreEqual(new[] { "Names(1, \"one\")", "Names(-2, \"minus two\")" }, results.Select(result => result.DisplayName).ToArray());
        CollectionAssert.AreEqual(new int?[] { 0, 1 }, results.Select(result => result.Row).ToArray());
        CollectionAssert.AreEqual(new[] { new RunValue("Integer", "1"), new RunValue("String", "one") },
            sessions.Arguments[sessions.Calls.IndexOf("Names(1, one)")].ToArray());
        CollectionAssert.AreEqual(new[] { new RunValue("Integer", "-2"), new RunValue("String", "minus two") },
            sessions.Arguments[sessions.Calls.IndexOf("Names(-2, minus two)")].ToArray());
    }

    [TestMethod]
    public async Task ARowThatDoesNotCoerce_FailsWithTheErrorItRaised_AndTheOtherRowsRun()
    {
        var module = Module().Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.TestCase, Number(1))
            .Annotate(TestAnnotations.TestCase, Text("one")).Procedure("Doubles", parameters: [Parameter("n")]);
        // the host Let-coerces a row's values to the parameters' types: "one" to a Long is a type mismatch.
        var sessions = new ScriptedSessions().Answer("Doubles", arguments => arguments[0].TypeName == "String" ? Error(13) : Completed());

        var results = await RunAsync(sessions, module);

        Assert.AreEqual(TestOutcome.Passed, results[0].Outcome);
        Assert.AreEqual(TestOutcome.Failed, results[1].Outcome);
        Assert.AreEqual(13, results[1].ErrorNumber);
    }

    [TestMethod]
    [DataRow(13, nameof(TestOutcome.Passed), DisplayName = "the error it names is raised: passed")]
    [DataRow(5, nameof(TestOutcome.Failed), DisplayName = "another error is raised: failed")]
    [DataRow(0, nameof(TestOutcome.Failed), DisplayName = "no error is raised: failed")]
    public async Task AnExpectedError_PassesTheTestOnlyWhenItIsTheErrorRaised(int raised, string expected)
    {
        var outcome = Enum.Parse<TestOutcome>(expected);
        var module = Module().Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.ExpectedError, Name("VBR00013")).Procedure("Mismatches");
        var sessions = new ScriptedSessions().Answer("Mismatches", raised == 0 ? Completed() : Error(raised));

        var results = await RunAsync(sessions, module);

        Assert.AreEqual(outcome, results[0].Outcome);
        if (outcome is TestOutcome.Failed)
        {
            StringAssert.Contains(results[0].Message, "VBR00013", "the failure names the error that was expected");
        }
    }

    [TestMethod]
    public async Task AnExpectedErrorOfTheProject_IsReadAsVbObjectErrorPlusItsNumber()
    {
        var plus = new VBBinaryOperatorExpressionNode("+", new SyntaxNodeId(TestModules.File.ToString(), [2_000_001]),
            new SourceLocation { Uri = TestModules.File },
            (ExpressionNode)Name("vbObjectError"), (ExpressionNode)Number(513));
        var module = Module().Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.ExpectedError, plus).Procedure("Raises");
        var sessions = new ScriptedSessions().Answer("Raises", Error(-2147221504 + 513));

        var results = await RunAsync(sessions, module);

        Assert.AreEqual(TestOutcome.Passed, results[0].Outcome);
    }

    [TestMethod]
    public async Task AFailedAssert_FailsTheTest_WithItsMessageAndLine_EvenWhenTheTestThenRaisesTheExpectedError()
    {
        var module = Module("Checks").Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.ExpectedError, Number(13)).Procedure("Raises");
        var sessions = new ScriptedSessions()
            .Answer("Checks", Completed(Report(AssertReports.Passed), Report(AssertReports.Failed, "1 <> 2", line: 9),
                Report(AssertReports.Failed, "later")))
            .Answer("Raises", Error(13, reports: [Report(AssertReports.Failed, "before the error")]));

        var results = await RunAsync(sessions, module);

        Assert.AreEqual(TestOutcome.Failed, results[0].Outcome);
        Assert.AreEqual(FailureKind.Assert, results[0].Failure);
        Assert.AreEqual("1 <> 2", results[0].Message, "the first failed Assert is the test's failure");
        Assert.AreEqual(9, results[0].Line);
        Assert.AreEqual(FailureKind.Assert, results[1].Failure);
    }

    [TestMethod]
    [DataRow(AssertReports.Inconclusive, nameof(TestOutcome.Inconclusive))]
    [DataRow(AssertReports.Passed, nameof(TestOutcome.Passed))]
    public async Task ATestWithNoFailedAssert_IsWhatItsAssertsSay(string kind, string expected)
    {
        var outcome = Enum.Parse<TestOutcome>(expected);
        var sessions = new ScriptedSessions().Answer("Checks", Completed(Report(kind)));

        var results = await RunAsync(sessions, Module("Checks"));

        Assert.AreEqual(outcome, results[0].Outcome);
    }

    [TestMethod]
    public async Task AnIgnoredTest_DoesNotRun()
    {
        var module = Module().Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.IgnoreTest).Procedure("Later");
        var sessions = new ScriptedSessions();

        var results = await RunAsync(sessions, module);

        Assert.AreEqual(TestOutcome.Ignored, results[0].Outcome);
        CollectionAssert.DoesNotContain(sessions.Calls, "Later");
        CollectionAssert.DoesNotContain(sessions.Calls, "TestInitialize");
    }

    // a run whose annotation is not valid does not happen: neither the test nor what would run it is called for, and the result says why.
    [TestMethod]
    public async Task ARunWithAProblem_FailsSayingWhy_AndTheTestIsNotCalled()
    {
        var module = Module().AnnotateWritten(TestAnnotations.TestMethod, [Name("checks")], textAfter: true).Procedure("Checks");
        var sessions = new ScriptedSessions();

        var test = (await RunAsync(sessions, module)).Single();

        Assert.AreEqual((TestOutcome.Failed, FailureKind.Error), (test.Outcome, test.Failure));
        Assert.AreEqual(string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_TextAfterAnnotation, TestAnnotations.TestMethod), test.Message);
        CollectionAssert.DoesNotContain(sessions.Calls, "Checks");
    }

    [TestMethod]
    public async Task AModuleThatFailsToInitialize_RunsNoTest_AndEachTestFailsNamingTheProcedure_ThenTheModuleIsCleanedUp()
    {
        var sessions = new ScriptedSessions().Answer("ModuleInitialize", Error(91));

        var results = await RunAsync(sessions, Module("First", "Second"));

        CollectionAssert.AreEqual(new[] { "ModuleInitialize", "ModuleCleanup" }, sessions.Calls);
        Assert.IsTrue(results.All(result => result is { Outcome: TestOutcome.Failed, Failure: FailureKind.Error, ErrorNumber: 91 }));
        StringAssert.Contains(results[0].Message, "ModuleInitialize");
    }

    [TestMethod]
    public async Task ATestSetupThatFails_KeepsTheTestFromRunning_AndTheCleanupStillRuns()
    {
        var sessions = new ScriptedSessions().Answer("TestInitialize", Error(9));

        var results = await RunAsync(sessions, Module("First"));

        CollectionAssert.AreEqual(new[] { "ModuleInitialize", "TestInitialize", "TestCleanup", "ModuleCleanup" }, sessions.Calls);
        Assert.AreEqual(9, results[0].ErrorNumber);
        StringAssert.Contains(results[0].Message, "TestInitialize");
    }

    [TestMethod]
    public async Task ATestCleanupThatFails_FailsATestThatPassed()
    {
        var sessions = new ScriptedSessions().Answer("TestCleanup", Error(52));

        var results = await RunAsync(sessions, Module("First"));

        Assert.AreEqual(TestOutcome.Failed, results[0].Outcome);
        Assert.AreEqual(52, results[0].ErrorNumber);
        StringAssert.Contains(results[0].Message, "TestCleanup");
    }

    [TestMethod]
    public async Task EachModule_RunsInASessionOfItsOwn_ClosedAfterItsRun()
    {
        var sessions = new ScriptedSessions();

        await new TestRunner(sessions).RunAsync([new TestProject(Project, [PlanOf(Module("First")), PlanOf(Module("Second"))])], CancellationToken.None);

        Assert.AreEqual(2, sessions.Opened);
        Assert.AreEqual(2, sessions.Closed);
    }

    // a project the host cannot load answers SyntaxError, its reasons in Diagnostics and no ErrorMessage: the test that did not run says them, whether it
    // was the module's setup or the test itself that the host refused.
    [TestMethod]
    [DataRow("ModuleInitialize")]
    [DataRow("First")]
    public async Task AProjectThatDoesNotLoad_FailsTheTest_WithTheHostsReasons(string refused)
    {
        var notLoaded = new HostRunSessionExecuteResult
        {
            Outcome = ExecutionOutcome.SyntaxError, Diagnostics = ["Method or data member not found: Setup", "Variable not defined: total"],
        };
        var sessions = new ScriptedSessions().Answer(refused, notLoaded);

        var test = (await RunAsync(sessions, Module("First"))).Single();

        Assert.AreEqual((TestOutcome.Failed, FailureKind.Error), (test.Outcome, test.Failure));
        StringAssert.Contains(test.Message, "Method or data member not found: Setup");
        StringAssert.Contains(test.Message, "Variable not defined: total");
    }
}

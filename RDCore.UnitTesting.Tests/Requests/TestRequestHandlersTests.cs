using RDCore.SDK.Extensibility;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Model.AST.Declarations;
using RDCore.SDK.Platform.Components;
using RDCore.SDK.Platform.Protocol;
using RDCore.SDK.Workspace;
using RDCore.UnitTesting.Protocol;
using RDCore.UnitTesting.Requests;
using RDCore.UnitTesting.Tests.Running;
using static RDCore.UnitTesting.Tests.TestModules;

namespace RDCore.UnitTesting.Tests.Requests;

// the test protocol as a client reaches it through the language server: rdcore/test/discover lists the workspace's tests and runs nothing; rdcore/test/run
// runs the tests it selects, sends each result as its run ends and answers the summary last.
[TestClass]
public sealed class TestRequestHandlersTests
{
    private static readonly Uri ProjectFile = new("file:///c:/tests/Tests.rdproj");

    private static readonly Uri Calculator = new("file:///c:/tests/Calculator.bas");

    public TestContext TestContext { get; set; } = null!;

    // a project whose test module MathTests has Adds, which passes, Divides, whose Assert in Calculator fails, Names with two rows, and Later, which is
    // ignored; and Calculator, a module that is not a test module.
    private static RecordingPlatform Platform()
    {
        var tests = new TestModules().Annotate(TestAnnotations.TestModule).Blank()
            .Annotate(TestAnnotations.TestMethod).Procedure("Adds")
            .Annotate(TestAnnotations.TestMethod, Text("Math")).Procedure("Divides")
            .Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.TestCase, Number(1)).Annotate(TestAnnotations.TestCase, Number(2))
            .Procedure("Names", parameters: [Parameter("n")])
            .Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.IgnoreTest).Procedure("Later");
        var calculator = new TestModules().Procedure("Divide");
        return new RecordingPlatform
        {
            Workspace = new WorkspaceModulesPayload([new DiagnoseProjectModulesPayload(ProjectFile, new RDCoreProject { Name = "Tests" },
            [
                new DiagnoseDocumentPayload(TestModules.File, 1, tests.Parse) { ModuleName = "MathTests", ModuleKind = ModuleType.StdModule },
                new DiagnoseDocumentPayload(Calculator, 1, calculator.Parse) { ModuleName = "Calculator", ModuleKind = ModuleType.StdModule },
            ])]),
            Execute = (execute, _) => new HostRunSessionExecuteResult
            {
                Outcome = ExecutionOutcome.Completed,
                Reports = execute.EntryPoint == "Divides"
                    ? [new RunReport { Library = "RDTest", Kind = "Failed", Message = "expected 3, actual 4", ModuleName = "Calculator", Line = 9 }]
                    : [],
            },
        };
    }

    // the results as the client is sent them, in the platform's log of requests: where each was sent among the runs.
    private sealed class RecordingResults(List<object> log) : ITestResultSink
    {
        public Task SendAsync(TestResultParams result, CancellationToken token)
        {
            log.Add(result);
            return Task.CompletedTask;
        }
    }

    private static IEnumerable<string> Log(RecordingPlatform platform) => platform.Sent.Select(sent => sent switch
    {
        RunExecuteParams execute => $"run {execute.EntryPoint}",
        TestResultParams result => $"result {result.DisplayName} {result.Outcome}",
        _ => null,
    }).OfType<string>();

    [TestMethod]
    public async Task Discover_ListsEachProjectsTestModules_WithTheirTestsRowsAndRanges_AndRunsNothing()
    {
        var platform = Platform();

        var discovery = await new DiscoverTestsHandler(platform).Handle(new DiscoverTests(), TestContext.CancellationToken);

        var project = discovery.Projects.Single();
        Assert.AreEqual(("Tests", ProjectFile.AbsoluteUri), (project.Name, project.ProjectFile));
        var module = project.Modules.Single();
        Assert.AreEqual(("MathTests", TestModules.File.AbsoluteUri), (module.Name, module.Uri), "Calculator has no test: it is not listed");
        CollectionAssert.AreEqual(new[] { "Adds", "Divides", "Names", "Later" }, module.Tests.Select(test => test.Name).ToArray());
        var names = module.Tests.Single(test => test.Name == "Names");
        CollectionAssert.AreEqual(new[] { (0, "Names(1)"), (1, "Names(2)") }, names.Rows.Select(row => (row.Row, row.DisplayName)).ToArray());
        Assert.IsEmpty(module.Tests.Single(test => test.Name == "Adds").Rows, "a test with no row runs once, and has no rows");
        Assert.AreEqual("Math", module.Tests.Single(test => test.Name == "Divides").Category);
        Assert.IsTrue(module.Tests.Single(test => test.Name == "Later").IsIgnored);
        // Adds is declared on line 2, below the module annotation and the blank line: "Public Sub " then its name.
        var adds = module.Tests.Single(test => test.Name == "Adds").Range;
        Assert.AreEqual((3, 11, 3, 15), (adds.StartLine, adds.StartCharacter, adds.EndLine, adds.EndCharacter));
        Assert.IsFalse(platform.Sent.OfType<RunOpenParams>().Any(), "discovery runs nothing");
    }

    [TestMethod]
    public async Task Run_SendsEachResultAsItsRunEnds_ThenAnswersTheSummary()
    {
        var platform = Platform();

        var summary = await new RunTestsHandler(platform, new RecordingResults(platform.Sent))
            .Handle(new RunTests { RunId = "run-1" }, TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[]
        {
            "run Adds", "result Adds Passed", "run Divides", "result Divides Failed", "run Names", "result Names(1) Passed", "run Names",
            "result Names(2) Passed", "result Later Ignored",
        }, Log(platform).ToArray());
        Assert.AreEqual(("run-1", 3, 1, 0, 1, 5), (summary.RunId, summary.Passed, summary.Failed, summary.Inconclusive, summary.Ignored, summary.ResultCount));
        var divides = platform.Sent.OfType<TestResultParams>().Single(result => result.Test == "Divides");
        Assert.AreEqual(("run-1", ProjectFile.AbsoluteUri, "MathTests", TestModules.File.AbsoluteUri),
            (divides.RunId, divides.ProjectFile, divides.Module, divides.ModuleUri));
        Assert.AreEqual((FailureKind.Assert, "expected 3, actual 4", "Math"), (divides.Failure, divides.Message, divides.Category));
        Assert.AreEqual(("Calculator", Calculator.AbsoluteUri, 9), (divides.Location!.Module, divides.Location.Uri, divides.Location.Line),
            "the failure is located in the module the Assert was called from, by its address in the project");
        CollectionAssert.AreEqual(new int?[] { 0, 1 }, platform.Sent.OfType<TestResultParams>().Where(result => result.Test == "Names")
            .Select(result => result.Row).ToArray());
    }

    [TestMethod]
    public async Task AFailureInAModuleThatIsNotTheProjects_IsLocated_WithNoAddress()
    {
        var platform = Platform();
        platform.Execute = (_, _) => new HostRunSessionExecuteResult
        {
            Outcome = ExecutionOutcome.Completed,
            Reports = [new RunReport { Library = "RDTest", Kind = "Failed", Message = "no", ModuleName = "Elsewhere", Line = 2 }],
        };

        await new RunTestsHandler(platform, new RecordingResults(platform.Sent)).Handle(
            new RunTests { RunId = "run-1", Tests = [new TestSelection { Test = "Adds" }] }, TestContext.CancellationToken);

        var location = platform.Sent.OfType<TestResultParams>().Single().Location!;
        Assert.AreEqual(("Elsewhere", null, 2), (location.Module, location.Uri, location.Line));
    }

    [TestMethod]
    [DataRow(null, "Divides", null, new[] { "run Divides" }, DisplayName = "a test, by its name")]
    [DataRow(null, "names", 1, new[] { "run Names" }, DisplayName = "a row of a test, the name in any case")]
    [DataRow("MathTests", null, null, new[] { "run Adds", "run Divides", "run Names", "run Names" }, DisplayName = "a module")]
    [DataRow("Calculator", null, null, new string[0], DisplayName = "a module with no test")]
    public async Task Run_RunsOnlyWhatItsSelectionNames(string? module, string? test, int? row, string[] runs)
    {
        var platform = Platform();

        var summary = await new RunTestsHandler(platform, new RecordingResults(platform.Sent)).Handle(
            new RunTests { RunId = "run-1", Tests = [new TestSelection { ProjectFile = ProjectFile.AbsoluteUri, Module = module, Test = test, Row = row }] },
            TestContext.CancellationToken);

        CollectionAssert.AreEqual(runs, Log(platform).Where(line => line.StartsWith("run ", StringComparison.Ordinal)).ToArray());
        Assert.AreEqual(platform.Sent.OfType<TestResultParams>().Count(), summary.ResultCount, "an ignored test is a result, with no run");
        if (runs.Length == 0)
        {
            Assert.IsFalse(platform.Sent.OfType<RunOpenParams>().Any(), "a module with nothing selected opens no session");
        }
    }

    [TestMethod]
    public async Task Run_OfAnotherProject_RunsNothing()
    {
        var platform = Platform();

        var summary = await new RunTestsHandler(platform, new RecordingResults(platform.Sent)).Handle(
            new RunTests { RunId = "run-1", Tests = [new TestSelection { ProjectFile = "file:///c:/other/Other.rdproj" }] }, TestContext.CancellationToken);

        Assert.AreEqual(0, summary.ResultCount);
        Assert.IsFalse(platform.Sent.OfType<RunOpenParams>().Any());
    }

    [TestMethod]
    public async Task ACancelledRun_Ends_AndTheResultsSentBeforeStand()
    {
        var platform = Platform();
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        var ran = platform.Execute;
        platform.Execute = (execute, token) =>
        {
            // the client cancels while Divides runs: the request to the host is answered as cancelled.
            if (execute.EntryPoint == "Divides")
            {
                cancel.Cancel();
                token.ThrowIfCancellationRequested();
            }

            return ran(execute, token);
        };

        await Assert.ThrowsAsync<OperationCanceledException>(() => new RunTestsHandler(platform, new RecordingResults(platform.Sent))
            .Handle(new RunTests { RunId = "run-1" }, cancel.Token), "a cancelled run is answered as cancelled");

        CollectionAssert.AreEqual(new[] { "result Adds Passed" }, Log(platform).Where(line => line.StartsWith("result ", StringComparison.Ordinal)).ToArray());
    }
}

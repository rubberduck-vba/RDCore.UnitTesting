using MediatR;
using OmniSharp.Extensions.JsonRpc;
using OmniSharp.Extensions.LanguageServer.Protocol.Server;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Platform;
using RDCore.UnitTesting.Protocol;
using RDCore.UnitTesting.Running;

namespace RDCore.UnitTesting.Requests;

// the test protocol's requests as the extension's connection carries them: the language server relays them from its client.
[Method(TestRequests.Discover, Direction.ClientToServer)]
internal sealed record class DiscoverTests : TestDiscoverParams, IRequest<TestDiscoveryResult>;

[Method(TestRequests.Run, Direction.ClientToServer)]
internal sealed record class RunTests : TestRunParams, IRequest<TestRunSummary>;

// where a run's results go as they come: to the language server, which relays them to its client.
internal interface ITestResultSink
{
    Task SendAsync(TestResultParams result, CancellationToken token);
}

internal sealed class LanguageServerResults(ILanguageServerFacade server) : ITestResultSink
{
    public Task SendAsync(TestResultParams result, CancellationToken token)
    {
        server.SendNotification(TestRequests.Result, result);
        return Task.CompletedTask;
    }
}

// rdcore/test/discover: the tests of the workspace, as rdc test finds them; it runs nothing.
internal sealed class DiscoverTestsHandler(IPlatformRequests requests) : IJsonRpcRequestHandler<DiscoverTests, TestDiscoveryResult>
{
    public async Task<TestDiscoveryResult> Handle(DiscoverTests request, CancellationToken cancellationToken)
        => TestProtocolRecords.DiscoveryOf(await WorkspaceTests.ReadAsync(requests, cancellationToken));
}

// rdcore/test/run: runs the tests the request selects as rdc test runs them, each test module in run sessions of its project, sends each result as its run
// ends, and answers the summary once the last has ended. A cancel ends the run, and the results sent stand.
internal sealed class RunTestsHandler(IPlatformRequests requests, ITestResultSink results) : IJsonRpcRequestHandler<RunTests, TestRunSummary>
{
    public async Task<TestRunSummary> Handle(RunTests request, CancellationToken cancellationToken)
    {
        var projects = WorkspaceTests.Select(await WorkspaceTests.ReadAsync(requests, cancellationToken), request.Tests);
        var summary = new TestRunSummary { RunId = request.RunId };
        foreach (var project in projects)
        {
            foreach (var module in project.Modules)
            {
                var runner = new TestRunner(new RunProcedureSessions(requests), async (result, token) =>
                {
                    summary = TestProtocolRecords.Count(summary, result.Outcome);
                    await results.SendAsync(TestProtocolRecords.ResultOf(request.RunId, project, module, result), token);
                });
                await runner.RunAsync(project.Uri, module, cancellationToken);
            }
        }

        return summary;
    }
}

// the protocol's records of what the runner knows.
internal static class TestProtocolRecords
{
    public static TestDiscoveryResult DiscoveryOf(IEnumerable<TestProject> projects) => new()
    {
        Projects = [.. projects.Select(project => new TestProjectInfo
        {
            Name = project.Name,
            ProjectFile = project.Uri.AbsoluteUri,
            Modules = [.. project.Modules.Select(module => new TestModuleInfo
            {
                Name = module.Name,
                Uri = module.Uri.AbsoluteUri,
                Tests = [.. module.Tests.Select(test => new TestInfo
                {
                    Name = test.Name,
                    Category = test.Category,
                    IsIgnored = test.IsIgnored,
                    Range = RangeOf(test.Range),
                    Rows = [.. test.Runs.Where(run => run.Row is not null)
                        .Select(run => new TestRowInfo { Row = run.Row!.Value, DisplayName = run.DisplayName })],
                })],
            })],
        })],
    };

    public static TestResultParams ResultOf(string runId, TestProject project, ModulePlan module, TestRunResult result) => new()
    {
        RunId = runId,
        ProjectFile = project.Uri.AbsoluteUri,
        Module = module.Name,
        ModuleUri = module.Uri.AbsoluteUri,
        Test = result.Test,
        Row = result.Row,
        DisplayName = result.DisplayName,
        Category = result.Category,
        Outcome = result.Outcome,
        Failure = result.Failure,
        Message = result.Message,
        ErrorNumber = result.ErrorNumber,
        Location = result.Line < 0 ? null : new TestLocation
        {
            Module = result.LineModule,
            Uri = project.ModuleUris.TryGetValue(result.LineModule, out var uri) ? uri.AbsoluteUri : null,
            Line = result.Line,
        },
        DurationMilliseconds = result.DurationMilliseconds,
        Output = [.. result.Output],
    };

    public static TestRunSummary Count(TestRunSummary summary, TestOutcome outcome) => (outcome switch
    {
        TestOutcome.Passed => summary with { Passed = summary.Passed + 1 },
        TestOutcome.Failed => summary with { Failed = summary.Failed + 1 },
        TestOutcome.Inconclusive => summary with { Inconclusive = summary.Inconclusive + 1 },
        _ => summary with { Ignored = summary.Ignored + 1 },
    }) with { ResultCount = summary.ResultCount + 1 };

    private static TestRange RangeOf(SourceRange range) => new()
    {
        StartLine = range.Start.Line, StartCharacter = range.Start.Character, EndLine = range.End.Line, EndCharacter = range.End.Character,
    };
}

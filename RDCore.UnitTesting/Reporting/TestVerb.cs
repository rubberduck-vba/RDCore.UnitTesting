using MediatR;
using OmniSharp.Extensions.LanguageServer.Protocol.Server;
using RDCore.SDK.Extensibility;
using RDCore.SDK.Extensibility.Commands;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Platform;
using RDCore.SDK.Platform.Protocol;
using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Running;

namespace RDCore.UnitTesting.Reporting;

// `rdc test <workspace> [--report junit <path>]`, as rdc runs it through the language server: the workspace's modules come from the language server, the
// tests are found in them as the diagnostics find them, and each project's test modules run in run sessions of that project. A relative report path is
// relative to the folder rdc ran in.
internal sealed class TestVerb(IPlatformRequests requests) : ICliVerb
{
    public async Task<int> ExecuteAsync(CliVerbRun run, CancellationToken token)
    {
        if (TestArguments.Parse(run.Arguments, out var error) is not { } arguments)
        {
            await run.Error.WriteLineAsync(error);
            return TestSummary.BadArguments;
        }

        if (arguments.JUnitPath is { } path)
        {
            arguments = arguments with { JUnitPath = Path.GetFullPath(path, run.WorkingFolder) };
        }

        var projects = await WorkspaceTests.ReadAsync(requests, token);
        return await new TestRunCommand(new RunProcedureSessions(requests)).RunAsync(arguments, projects, run.Out, token);
    }
}

// the extension's requests to the language server, over the connection the verb runs on.
internal sealed class LanguageServerRequests(ILanguageServerFacade server) : IPlatformRequests
{
    public async Task<TResult> SendAsync<TParams, TResult>(TParams request, CancellationToken token) where TParams : IRequest<TResult>
        => await server.SendRequest(request, token);
}

using RDCore.SDK.Extensibility;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Platform;
using RDCore.SDK.Platform.Protocol;
using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;
using System.Collections.Immutable;

namespace RDCore.UnitTesting.Running;

// a project of the workspace, with its test modules, each run in a session of its own. ModuleUris holds every module of the project, test module or not,
// by name: where a failure in a procedure the test called is.
internal sealed record class TestProject(Uri Uri, ImmutableArray<ModulePlan> Modules)
{
    public string Name { get; init; } = string.Empty;

    public ImmutableDictionary<string, Uri> ModuleUris { get; init; } = ImmutableDictionary<string, Uri>.Empty.WithComparers(StringComparer.OrdinalIgnoreCase);
}

// the tests of the workspace, as the language server gives its modules: each project's test modules, found as the diagnostics find them.
internal static class WorkspaceTests
{
    public static async Task<ImmutableArray<TestProject>> ReadAsync(IPlatformRequests requests, CancellationToken token)
    {
        var answer = await requests.SendAsync<WorkspaceModulesParams, PlatformJsonEnvelope>(new WorkspaceModulesParams(), token);
        // a module's syntax tree is as deep as its code nests: it is read, and its tests found, on a thread with the stack the platform's parse has.
        return LargeStackThread.Run(() => Of(answer.Unwrap<WorkspaceModulesPayload>()));
    }

    public static ImmutableArray<TestProject> Of(WorkspaceModulesPayload workspace)
        => [.. workspace.Projects.Select(project => new TestProject(project.ProjectFile,
            [.. TestPlans.Of(project.Modules.SelectMany(module => TestDiscovery.Of(ModuleAnalyzerHost.ContextOf(module))))])
        {
            Name = project.Project.Name,
            ModuleUris = project.Modules.Where(module => module.ModuleName is { Length: > 0 })
                .GroupBy(module => module.ModuleName!, StringComparer.OrdinalIgnoreCase)
                .ToImmutableDictionary(group => group.Key, group => group.First().DocumentUri, StringComparer.OrdinalIgnoreCase),
        })];

    // the tests the selections name, each once, in the workspace's order: a project, module, test or row a selection leaves null is every one. A module
    // with none of its tests selected is not run, so its setup and cleanup do not run either. No selection is every test.
    public static ImmutableArray<TestProject> Select(ImmutableArray<TestProject> projects, IReadOnlyList<TestSelection> selections)
    {
        if (selections.Count == 0)
        {
            return projects;
        }

        bool Names(string? selected, string name) => selected is null || string.Equals(selected, name, StringComparison.OrdinalIgnoreCase);

        return [.. projects.Select(project =>
        {
            var inProject = selections.Where(selection => selection.ProjectFile is null || UriOf(selection.ProjectFile) == project.Uri).ToArray();
            return project with
            {
                Modules = [.. project.Modules.Select(module =>
                {
                    var inModule = inProject.Where(selection => Names(selection.Module, module.Name)).ToArray();
                    return module with
                    {
                        Tests = [.. module.Tests.Select(test =>
                        {
                            var forTest = inModule.Where(selection => Names(selection.Test, test.Name)).ToArray();
                            return test with
                            {
                                Runs = [.. test.Runs.Where(run => forTest.Any(selection => selection.Row is null || selection.Row == run.Row))],
                            };
                        }).Where(test => test.Runs.Length > 0)],
                    };
                }).Where(module => module.Tests.Length > 0)],
            };
        }).Where(project => project.Modules.Length > 0)];
    }

    private static Uri? UriOf(string text) => Uri.TryCreate(text, UriKind.Absolute, out var uri) ? uri : null;
}

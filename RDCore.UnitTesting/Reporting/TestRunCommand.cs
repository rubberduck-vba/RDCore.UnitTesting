using RDCore.UnitTesting.Running;
using System.Collections.Immutable;
using System.Globalization;

namespace RDCore.UnitTesting.Reporting;

// what `rdc test` does once its arguments are read and the workspace's tests are found: it runs every project's test modules, prints a line for each run
// and the summary line last, writes the JUnit file when it was asked for, and answers the exit code (TestSummary).
internal sealed class TestRunCommand(ITestRunSessions sessions)
{
    public async Task<int> RunAsync(TestArguments arguments, IReadOnlyList<TestProject> projects, TextWriter output, CancellationToken token)
    {
        var runner = new TestRunner(sessions);
        var results = ImmutableArray.CreateBuilder<ModuleResult>();
        foreach (var project in projects)
        {
            foreach (var module in project.Modules)
            {
                var result = await runner.RunAsync(project.Uri, module, token);
                foreach (var test in result.Tests)
                {
                    await output.WriteLineAsync(LineOf(test));
                }

                results.Add(result);
            }
        }

        if (arguments.JUnitPath is { } path)
        {
            JUnitReport.Write(results, path);
        }

        var summary = TestSummary.Of(results);
        await output.WriteLineAsync(summary.Line);
        return summary.ExitCode;
    }

    // a run as the console shows it: its outcome, its name, where it failed and why. The outcome and the location are invariant, as the summary line is,
    // so a build's log reads the same in every language; the message is in the user interface's.
    private static string LineOf(TestRunResult test)
    {
        var line = $"{test.Outcome,-12} {test.Module}.{test.DisplayName}";
        if (test.Line >= 0)
        {
            line += string.Create(CultureInfo.InvariantCulture, $" [{test.LineModule}:{test.Line + 1}]");
        }

        return test.Message is { Length: > 0 } message ? $"{line} {message}" : line;
    }
}

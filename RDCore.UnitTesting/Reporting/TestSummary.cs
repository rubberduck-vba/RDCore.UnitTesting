using RDCore.UnitTesting.Protocol;
using RDCore.UnitTesting.Running;
using System.Globalization;

namespace RDCore.UnitTesting.Reporting;

// the counts of a run, and what `rdc test` says of them: its last line, in a format CI can read whatever the language of the user interface, and its exit
// code. Failed counts every failed run, a failed Assert or an error; Skipped counts the Ignored and the Inconclusive ones.
internal sealed record class TestSummary(int Passed, int Failed, int Skipped)
{
    // nothing failed.
    public const int Success = 0;

    // a test failed, by an Assert or an error.
    public const int TestsFailed = 1;

    // the verb's arguments could not be run: the run did not start.
    public const int BadArguments = 2;

    public static TestSummary Of(IEnumerable<ModuleResult> modules)
    {
        var tests = modules.SelectMany(module => module.Tests).ToArray();
        return new TestSummary(tests.Count(test => test.Outcome is TestOutcome.Passed), tests.Count(test => test.Outcome is TestOutcome.Failed),
            tests.Count(test => test.Outcome is TestOutcome.Ignored or TestOutcome.Inconclusive));
    }

    public int ExitCode => Failed > 0 ? TestsFailed : Success;

    // "Passed: 3, Failed: 1, Skipped: 0", never translated.
    public string Line => string.Create(CultureInfo.InvariantCulture, $"Passed: {Passed}, Failed: {Failed}, Skipped: {Skipped}");
}

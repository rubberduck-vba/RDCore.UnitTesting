using RDCore.SDK.Platform.Protocol;
using RDCore.UnitTesting.Protocol;
using RDCore.UnitTesting.Reporting;
using RDCore.UnitTesting.Running;
using RDCore.UnitTesting.Tests.Running;
using System.Xml.Linq;
using static RDCore.UnitTesting.Tests.Running.ScriptedSessions;

namespace RDCore.UnitTesting.Tests.Reporting;

/// <summary>
/// `rdc test`, once the workspace's tests are found: its arguments, the console's lines, the JUnit file and the exit code.
/// </summary>
[TestClass]
public sealed class TestRunCommandTests
{
    private static TestProject Project(params string[] tests)
        => new(new Uri("file:///c:/tests/Tests.rdproj"),
        [
            new ModulePlan("MathTests", new Uri("file:///c:/tests/MathTests.bas"), [], [], [], [],
                [.. tests.Select(test => new TestPlan(test, null, false, [new TestRow(null, test, [])], null))]),
        ]);

    [TestMethod]
    public async Task EachRun_IsALineOfItsOutcomeAndName_WhereAndWhyItFailed_AndTheSummaryLineIsLast()
    {
        var sessions = new ScriptedSessions().Answer("Divides", Completed(Report(TestReportKinds.Failed, "expected 3, actual 4", line: 11)));
        using var output = new StringWriter();

        var exit = await new TestRunCommand(sessions).RunAsync(new TestArguments("c:/tests", null), [Project("Adds", "Divides")], output,
            CancellationToken.None);

        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.AreEqual(TestSummary.TestsFailed, exit);
        Assert.HasCount(3, lines);
        Assert.IsTrue(lines[0].StartsWith("Passed", StringComparison.Ordinal) && lines[0].Contains("MathTests.Adds"), lines[0]);
        StringAssert.StartsWith(lines[1], "Failed");
        StringAssert.Contains(lines[1], "MathTests.Divides");
        StringAssert.Contains(lines[1], "[MathTests:12]", "the line, counted from 1");
        StringAssert.Contains(lines[1], "expected 3, actual 4");
        Assert.AreEqual(TestSummary.Of([new ModuleResult("MathTests", new Uri("file:///c:/tests/MathTests.bas"),
        [
            new TestRunResult("MathTests", "Adds", null, "Adds", null, TestOutcome.Passed),
            new TestRunResult("MathTests", "Divides", null, "Divides", null, TestOutcome.Failed),
        ])]).Line, lines[2]);
    }

    [TestMethod]
    public async Task AnErrorRaisedInAModuleTheTestCalled_IsLocatedInThatModule()
    {
        var sessions = new ScriptedSessions().Answer("Divides", Error(11, line: 9, module: "Calculator"));
        using var output = new StringWriter();

        await new TestRunCommand(sessions).RunAsync(new TestArguments("c:/tests", null), [Project("Divides")], output, CancellationToken.None);

        StringAssert.Contains(output.ToString().Split(Environment.NewLine)[0], "MathTests.Divides [Calculator:10]");
    }

    [TestMethod]
    public async Task TheJUnitFile_IsWrittenWhereTheArgumentsSay()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"rdtest-{Guid.NewGuid():N}");
        var path = Path.Combine(folder, "reports", "tests.xml");
        try
        {
            await new TestRunCommand(new ScriptedSessions()).RunAsync(new TestArguments("c:/tests", path), [Project("Adds")], TextWriter.Null,
                CancellationToken.None);

            var suite = XDocument.Load(path).Root!.Element("testsuite")!;
            Assert.AreEqual(("MathTests", "Adds"), (suite.Attribute("name")?.Value, suite.Element("testcase")?.Attribute("name")?.Value));
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    [TestMethod]
    [DataRow("c:/tests")]
    [DataRow("c:/tests", "--report", "junit", "out/tests.xml")]
    [DataRow("--REPORT", "JUnit", "out/tests.xml", "c:/tests")]
    public void TheArguments_NameTheWorkspace_AndTheJUnitFileWhenThereIsOne(params string[] args)
    {
        var parsed = TestArguments.Parse(args, out var error);

        Assert.IsNull(error);
        Assert.AreEqual("c:/tests", parsed?.Workspace);
        Assert.AreEqual(args.Contains("out/tests.xml") ? "out/tests.xml" : null, parsed?.JUnitPath);
    }

    [TestMethod]
    [DataRow(new string[0], DisplayName = "no workspace")]
    [DataRow(new[] { "c:/tests", "c:/other" }, DisplayName = "two workspaces")]
    [DataRow(new[] { "c:/tests", "--verbose" }, DisplayName = "an option it does not take")]
    [DataRow(new[] { "c:/tests", "--report", "junit" }, DisplayName = "a report with no path")]
    [DataRow(new[] { "c:/tests", "--report", "html", "out/tests.html" }, DisplayName = "a format it does not write")]
    public void ArgumentsItDoesNotTake_AreAnError_ThatTheVerbExitsWith(string[] args)
    {
        Assert.IsNull(TestArguments.Parse(args, out var error));
        Assert.IsFalse(string.IsNullOrEmpty(error));
    }
}

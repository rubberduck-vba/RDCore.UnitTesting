using RDCore.SDK.Runtime.Libraries;
using RDCore.UnitTesting.Protocol;
using RDCore.UnitTesting.Reporting;
using RDCore.UnitTesting.Running;
using System.Xml.Linq;

namespace RDCore.UnitTesting.Tests.Reporting;

/// <summary>
/// What `rdc test` gives a build: the JUnit XML file CI tools read, its summary line and its exit code.
/// </summary>
[TestClass]
public sealed class ReportTests
{
    private static TestRunResult Result(string module, string name, TestOutcome outcome, FailureKind failure = FailureKind.None, int error = 0)
        => new(module, name, null, name, null, outcome) { Failure = failure, ErrorNumber = error, Message = $"{name} said so", DurationMilliseconds = 1500 };

    private static readonly ModuleResult[] Run =
    [
        new("MathTests", new("file:///c:/tests/MathTests.bas"),
        [
            Result("MathTests", "Adds", TestOutcome.Passed),
            Result("MathTests", "Divides", TestOutcome.Failed, FailureKind.Assert),
            Result("MathTests", "Overflows", TestOutcome.Failed, FailureKind.Error, error: 6) with { Output = ["first line", "second line"] },
        ]),
        new("TextTests", new("file:///c:/tests/TextTests.bas"),
        [
            Result("TextTests", "Later", TestOutcome.Ignored),
            Result("TextTests", "Unsure", TestOutcome.Inconclusive),
        ]),
    ];

    private static XDocument JUnit()
    {
        using var stream = new MemoryStream();
        JUnitReport.Write(Run, stream);
        stream.Position = 0;
        return XDocument.Load(stream);
    }

    private static string Attribute(XElement element, string name) => element.Attribute(name)?.Value ?? $"no {name}";

    [TestMethod]
    public void TheJUnitFile_HasASuiteForEachModule_AndACaseForEachRun_WithTheirCounts()
    {
        var root = JUnit().Root!;

        Assert.AreEqual("testsuites", root.Name.LocalName);
        CollectionAssert.AreEqual(new[] { "5", "1", "1", "2" },
            new[] { "tests", "failures", "errors", "skipped" }.Select(name => Attribute(root, name)).ToArray());
        var suites = root.Elements("testsuite").ToArray();
        CollectionAssert.AreEqual(new[] { "MathTests", "TextTests" }, suites.Select(suite => Attribute(suite, "name")).ToArray());
        CollectionAssert.AreEqual(new[] { "3", "1", "1", "0" },
            new[] { "tests", "failures", "errors", "skipped" }.Select(name => Attribute(suites[0], name)).ToArray());
        CollectionAssert.AreEqual(new[] { "Adds", "Divides", "Overflows" },
            suites[0].Elements("testcase").Select(test => Attribute(test, "name")).ToArray());
        Assert.IsTrue(suites[0].Elements("testcase").All(test => Attribute(test, "classname") == "MathTests"));
        Assert.AreEqual("1.5", Attribute(suites[0].Elements("testcase").First(), "time"), "seconds, written in the invariant culture");
    }

    [TestMethod]
    public void AFailedAssert_IsAFailure_AnUnexpectedError_IsAnErrorOfItsNumber_AndAnIgnoredOrInconclusiveTest_IsSkipped()
    {
        var cases = JUnit().Descendants("testcase").ToDictionary(test => Attribute(test, "name"));

        Assert.IsFalse(cases["Adds"].HasElements, "a passed test is a case alone");
        Assert.AreEqual("Divides said so", Attribute(cases["Divides"].Element("failure")!, "message"));
        Assert.AreEqual("6", Attribute(cases["Overflows"].Element("error")!, "type"));
        Assert.AreEqual("first line\nsecond line", cases["Overflows"].Element("system-out")!.Value);
        Assert.IsNotNull(cases["Later"].Element("skipped"));
        Assert.IsNotNull(cases["Unsure"].Element("skipped"));
    }

    [TestMethod]
    public void TheJUnitFile_IsUtf8_WithNoByteOrderMark()
    {
        using var stream = new MemoryStream();

        JUnitReport.Write(Run, stream);

        CollectionAssert.AreEqual("<?xml"u8.ToArray(), stream.ToArray()[..5]);
    }

    [TestMethod]
    public void TheSummaryLine_CountsFailedRunsAsFailed_AndIgnoredOrInconclusiveOnesAsSkipped()
    {
        Assert.AreEqual("Passed: 1, Failed: 2, Skipped: 2", TestSummary.Of(Run).Line);
    }

    [TestMethod]
    public void TheExitCode_IsOneWhenARunFailed_AndZeroOtherwise()
    {
        Assert.AreEqual(TestSummary.TestsFailed, TestSummary.Of(Run).ExitCode);
        Assert.AreEqual(TestSummary.Success, TestSummary.Of([Run[1]]).ExitCode, "an ignored or an inconclusive test fails nothing");
    }

    // legacy Rubberduck's Assert, whose members and parameters a ported test module calls as they are.
    private static readonly (string Name, string[] Parameters)[] LegacyAssert =
    [
        ("IsTrue", ["Condition", "Message"]), ("IsFalse", ["Condition", "Message"]),
        ("IsNothing", ["Value", "Message"]), ("IsNotNothing", ["Value", "Message"]),
        ("AreEqual", ["Expected", "Actual", "Message"]), ("AreNotEqual", ["Expected", "Actual", "Message"]),
        ("AreSame", ["Expected", "Actual", "Message"]), ("AreNotSame", ["Expected", "Actual", "Message"]),
        ("SequenceEquals", ["Expected", "Actual", "Message"]), ("NotSequenceEquals", ["Expected", "Actual", "Message"]),
        ("Fail", ["Message"]), ("Inconclusive", ["Message"]), ("Succeed", []),
    ];

    [TestMethod]
    public void RDTest_IsALibraryThePlatformReads_WhoseAssertModuleHasLegacyRubberducksMembers()
    {
        var description = LibraryJson.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Symbols", "RDTest.json")));

        Assert.AreEqual("RDTest", description.Name);
        var assert = description.Modules.Single(module => module.Name == "Assert");
        CollectionAssert.AreEquivalent(LegacyAssert.Select(member => member.Name).ToArray(), assert.Members.Select(member => member.Name).ToArray());
        foreach (var (name, parameters) in LegacyAssert)
        {
            var member = assert.Members.Single(candidate => candidate.Name == name);
            CollectionAssert.AreEqual(parameters, member.Parameters.Select(parameter => parameter.Name).ToArray(), name);
            if (member.Parameters.LastOrDefault() is { } message)
            {
                Assert.IsTrue(message is { Name: "Message", IsOptional: true, DefaultValue: "\"\"" }, $"{name}'s Message is optional, \"\" by default");
            }
        }
    }
}

using RDCore.UnitTesting.Protocol;
using RDCore.UnitTesting.Running;
using System.Globalization;
using System.Text;
using System.Xml;

namespace RDCore.UnitTesting.Reporting;

// the JUnit XML file of a run, which CI tools read: one testsuite per test module and one testcase per run of a test (a '@TestCase row is a run of its
// own). A failed Assert is a <failure>, an error the test did not expect an <error> whose type is the error's number, and an Ignored or Inconclusive
// test <skipped>. Times are in seconds; the file is UTF-8 with no byte order mark, and its numbers are invariant.
internal static class JUnitReport
{
    public static void Write(IReadOnlyList<ModuleResult> modules, Stream stream)
    {
        var settings = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false), Async = false };
        using var writer = XmlWriter.Create(stream, settings);
        writer.WriteStartDocument();
        writer.WriteStartElement("testsuites");
        WriteCounts(writer, modules.SelectMany(module => module.Tests).ToArray());
        foreach (var module in modules)
        {
            writer.WriteStartElement("testsuite");
            writer.WriteAttributeString("name", module.Module);
            WriteCounts(writer, module.Tests);
            foreach (var test in module.Tests)
            {
                WriteTest(writer, test);
            }

            writer.WriteEndElement();
        }

        writer.WriteEndElement();
        writer.WriteEndDocument();
    }

    public static void Write(IReadOnlyList<ModuleResult> modules, string path)
    {
        if (Path.GetDirectoryName(Path.GetFullPath(path)) is { } folder)
        {
            Directory.CreateDirectory(folder);
        }

        using var file = File.Create(path);
        Write(modules, file);
    }

    private static void WriteCounts(XmlWriter writer, IReadOnlyCollection<TestRunResult> tests)
    {
        writer.WriteAttributeString("tests", Invariant(tests.Count));
        writer.WriteAttributeString("failures", Invariant(tests.Count(test => test.Failure is FailureKind.Assert)));
        writer.WriteAttributeString("errors", Invariant(tests.Count(test => test.Failure is FailureKind.Error)));
        writer.WriteAttributeString("skipped", Invariant(tests.Count(test => test.Outcome is TestOutcome.Ignored or TestOutcome.Inconclusive)));
        writer.WriteAttributeString("time", Seconds(tests.Sum(test => test.DurationMilliseconds)));
    }

    private static void WriteTest(XmlWriter writer, TestRunResult test)
    {
        writer.WriteStartElement("testcase");
        writer.WriteAttributeString("classname", test.Module);
        writer.WriteAttributeString("name", test.DisplayName);
        writer.WriteAttributeString("time", Seconds(test.DurationMilliseconds));
        switch (test)
        {
            case { Failure: FailureKind.Assert }:
                writer.WriteStartElement("failure");
                writer.WriteAttributeString("message", test.Message ?? string.Empty);
                writer.WriteAttributeString("type", "Assert");
                writer.WriteEndElement();
                break;
            case { Failure: FailureKind.Error }:
                writer.WriteStartElement("error");
                writer.WriteAttributeString("message", test.Message ?? string.Empty);
                writer.WriteAttributeString("type", Invariant(test.ErrorNumber));
                writer.WriteEndElement();
                break;
            case { Outcome: TestOutcome.Ignored or TestOutcome.Inconclusive }:
                writer.WriteStartElement("skipped");
                if (test.Message is { } message)
                {
                    writer.WriteAttributeString("message", message);
                }

                writer.WriteEndElement();
                break;
        }

        if (test.Output.Length > 0)
        {
            writer.WriteElementString("system-out", string.Join("\n", test.Output));
        }

        writer.WriteEndElement();
    }

    private static string Invariant(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Seconds(long milliseconds) => (milliseconds / 1000d).ToString("0.###", CultureInfo.InvariantCulture);
}

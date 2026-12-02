using Newtonsoft.Json.Linq;
using RDCore.SDK.Server.Serialization;
using RDCore.UnitTesting.Protocol;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RDCore.UnitTesting.Tests.Protocol;

// the protocol's records go over the extension's connection with the serializer the platform's servers use (OmniSharp's, Newtonsoft), and a client reads
// and writes them with its own: System.Text.Json's web defaults stand for it. Both must write the same JSON, and each must read what the other wrote.
[TestClass]
public sealed class TestProtocolJsonTests
{
    private static readonly JsonSerializerOptions ClientOptions = new(JsonSerializerDefaults.Web);

    private static readonly Newtonsoft.Json.JsonSerializer ServerSerializer = new PullDiagnosticsLspSerializer().JsonSerializer;

    private static TestResultParams Result => new()
    {
        RunId = "run-1", ProjectFile = "file:///c:/work/.rdproj", Module = "CalculatorTests", ModuleUri = "file:///c:/work/CalculatorTests.bas",
        Test = "Divide", Row = 1, DisplayName = "Divide(6, 0)", Category = "Math", Outcome = TestOutcome.Failed, Failure = FailureKind.Error,
        Message = "Division by zero", ErrorNumber = 11, Location = new TestLocation { Module = "Calculator", Uri = "file:///c:/work/Calculator.bas", Line = 9 },
        DurationMilliseconds = 3, Output = ["first", "second"],
    };

    // what a passed test's run leaves null: no row, no category, no message, no location.
    private static TestResultParams Passed => new()
    {
        RunId = "run-1", ProjectFile = "file:///c:/work/.rdproj", Module = "CalculatorTests", ModuleUri = "file:///c:/work/CalculatorTests.bas",
        Test = "Add", DisplayName = "Add", Outcome = TestOutcome.Passed,
    };

    private static TestDiscoveryResult Discovery => new()
    {
        Projects =
        [
            new TestProjectInfo
            {
                Name = "Work", ProjectFile = "file:///c:/work/.rdproj",
                Modules =
                [
                    new TestModuleInfo
                    {
                        Name = "CalculatorTests", Uri = "file:///c:/work/CalculatorTests.bas",
                        Tests =
                        [
                            new TestInfo
                            {
                                Name = "Divide", Category = "Math", IsIgnored = true,
                                Range = new TestRange { StartLine = 4, StartCharacter = 11, EndLine = 4, EndCharacter = 17 },
                                Rows = [new TestRowInfo { Row = 0, DisplayName = "Divide(6, 3)" }],
                            },
                        ],
                    },
                ],
            },
        ],
    };

    private static TestRunParams Run => new()
    {
        RunId = "run-1", Tests = [new TestSelection { ProjectFile = "file:///c:/work/.rdproj", Module = "CalculatorTests", Test = "Divide", Row = 0 }],
    };

    private static TestRunSummary Summary => new() { RunId = "run-1", Passed = 1, Failed = 2, Inconclusive = 3, Ignored = 4, ResultCount = 10 };

    public static IEnumerable<object[]> Records =>
    [
        [Result, typeof(TestResultParams)],
        [Passed, typeof(TestResultParams)],
        [new TestRunParams { RunId = "run-2" }, typeof(TestRunParams)],
        [Discovery, typeof(TestDiscoveryResult)],
        [Run, typeof(TestRunParams)],
        [Summary, typeof(TestRunSummary)],
    ];

    [TestMethod]
    [DynamicData(nameof(Records))]
    public void TheServerAndAClient_WriteTheSameJson(object record, Type type)
    {
        var server = JToken.FromObject(record, ServerSerializer).ToString(Newtonsoft.Json.Formatting.None);
        var client = JsonSerializer.Serialize(record, type, ClientOptions);

        Assert.IsTrue(JsonNode.DeepEquals(JsonNode.Parse(client), JsonNode.Parse(server)), $"server: {server}{Environment.NewLine}client: {client}");
    }

    [TestMethod]
    [DynamicData(nameof(Records))]
    public void AClient_ReadsWhatTheServerWrote(object record, Type type)
    {
        var server = JToken.FromObject(record, ServerSerializer).ToString(Newtonsoft.Json.Formatting.None);

        var read = JsonSerializer.Deserialize(server, type, ClientOptions);

        Assert.AreEqual(JsonSerializer.Serialize(record, type, ClientOptions), JsonSerializer.Serialize(read, type, ClientOptions));
    }

    [TestMethod]
    [DynamicData(nameof(Records))]
    public void TheServer_ReadsWhatAClientWrote(object record, Type type)
    {
        var client = JsonSerializer.Serialize(record, type, ClientOptions);

        var read = JToken.Parse(client).ToObject(type, ServerSerializer);

        Assert.AreEqual(client, JsonSerializer.Serialize(read, type, ClientOptions));
    }

    [TestMethod]
    public void AnOutcome_IsItsNumber()
    {
        var json = JsonNode.Parse(JToken.FromObject(Result, ServerSerializer).ToString())!;

        Assert.AreEqual(2, json["outcome"]!.GetValue<int>());
        Assert.AreEqual(2, json["failure"]!.GetValue<int>());
    }
}

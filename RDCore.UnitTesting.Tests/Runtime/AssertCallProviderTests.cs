using NSubstitute;
using RDCore.SDK.Extensibility;
using RDCore.SDK.Extensibility.Libraries;
using RDCore.SDK.Model.Errors;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Model.Symbols;
using RDCore.SDK.Model.Symbols.Abstract;
using RDCore.SDK.Model.Symbols.VBProject;
using RDCore.SDK.Model.Types.Abstract;
using RDCore.SDK.Model.Types;
using RDCore.SDK.Model.Values;
using RDCore.SDK.Model.Values.Abstract;
using RDCore.SDK.Model.Values.Intrinsic;
using RDCore.SDK.Model.Values.Runtime;
using RDCore.SDK.Runtime.Abstract.Execution;
using RDCore.SDK.Runtime.Libraries;
using RDCore.SDK.Runtime.Shared;
using RDCore.UnitTesting.Runtime;
using System.Diagnostics.CodeAnalysis;

namespace RDCore.UnitTesting.Tests.Runtime;

/// <summary>
/// RDTest's Assert, as the environment host runs a test's calls to it: each check reports what it found and returns, so the test goes on; the comparison is
/// the runtime's.
/// </summary>
[TestClass]
public sealed class AssertCallProviderTests
{
    // the members of RDTest's Assert module as the platform reads them from the extension's description.
    private static readonly IReadOnlyList<VBProcedureMemberSymbol> AssertMembers = new LibrarySymbolReader(new Uri("file:///c:/workspace/"), Environment.Is64BitProcess)
        .Read([LibraryJson.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Symbols", "RDTest.json")))])
        .OfType<VBProcedureMemberSymbol>()
        .Where(member => member.GetProperty(SymbolProperties.Library) == "RDTest")
        .ToArray();

    private static readonly SourceLocation CallSite = new(new Uri("file:///c:/workspace/MathTests.bas"), new SourceRange(11, 4, 11, 30));

    private static readonly VBObjectValue AnObject = new(new VBRuntimeObjectId());
    private static readonly VBObjectValue AnotherObject = new(new VBRuntimeObjectId());

    private static VBArrayValue Array((int, int)[] bounds, params int[] elements)
    {
        var array = new VBResizableArrayValue(bounds, VBLongType.TypeInfo);
        for (var index = 0; index < elements.Length; index++)
        {
            Assert.IsTrue(array.TryLetElementAt(index, new VBLongValue(elements[index])), "the array takes the element");
        }

        return array;
    }

    // a runtime that records what is reported, and compares as the test says the host does.
    private sealed class RecordingRuntime : IExtensionRuntime, IExtensionComparison
    {
        public List<(string Kind, string? Message, SourceLocation CallSite)> Reports { get; } = [];

        public List<(VBTypedValue Left, VBTypedValue Right)> Compared { get; } = [];

        // by default: Null to anything is Null, an object to a value is error 13, two values are equal when their invariant text is.
        public Func<VBTypedValue, VBTypedValue, RuntimeSemanticsEvaluationResult> Equality { get; set; } = (left, right) =>
            (Held(left), Held(right)) switch
            {
                (VBNullValue, _) or (_, VBNullValue) => RuntimeSemanticsEvaluationResult.Success(new VBNullValue()),
                (VBObjectValue, VBObjectValue) => Answer(false),
                (VBObjectValue, _) or (_, VBObjectValue) => RuntimeSemanticsEvaluationResult.Error(
                    new VBRuntimeErrorInfo(13, default, "Type mismatch", "Type mismatch")),
                var (l, r) => Answer(l.ToRunValue()?.Value == r.ToRunValue()?.Value),
            };

        public IExtensionComparison Compare => this;

        public RuntimeSemanticsEvaluationResult Equal(VBTypedValue left, VBTypedValue right)
        {
            Compared.Add((left, right));
            return Equality(left, right);
        }

        public RuntimeSemanticsEvaluationResult Is(VBTypedValue left, VBTypedValue right)
            => (Held(left), Held(right)) switch
            {
                (VBObjectValue l, VBObjectValue r) => Answer(l.Value.Equals(r.Value)),
                _ => RuntimeSemanticsEvaluationResult.Error(new VBRuntimeErrorInfo(424, default, "Object required", "Object required")),
            };

        public RuntimeSemanticsEvaluationResult LetCoerce(VBTypedValue value, VBType type) => throw new NotSupportedException();

        public void Report(string kind, string? message, SourceLocation callSite) => Reports.Add((kind, message, callSite));

        // Assert holds no object of its own, and raises no error: a failed check is a report.
        public VBObjectValue Wrap(object handle, string className, Action<object>? released = null) => throw new NotSupportedException();

        public bool TryUnwrap<T>(IRuntimeValue value, [NotNullWhen(true)] out T? handle) where T : class => throw new NotSupportedException();

        public VBTypedValue Hold(object handle, VBTypedValue value) => throw new NotSupportedException();

        public RuntimeSemanticsEvaluationResult Error(int number, SourceLocation location, string verbose) => throw new NotSupportedException();

        public RuntimeSemanticsEvaluationResult Error(int number, string? description, string? source, SourceLocation location, string verbose)
            => throw new NotSupportedException();

        public IExtensionJson Json => throw new NotSupportedException();

        private static RuntimeSemanticsEvaluationResult Answer(bool answer) => RuntimeSemanticsEvaluationResult.Success(new VBBooleanValue(answer));

        private static VBTypedValue Held(VBTypedValue value) => value is VBVariantValue { TypedValue: var held } ? Held(held) : value;
    }

    // calls a member of Assert as a test's code does: each argument passed as its parameter declares it, a Variant wrapping a value, ByVal.
    private static (RuntimeSemanticsEvaluationResult Result, RecordingRuntime Runtime) Call(string member, params VBTypedValue[] arguments)
        => Call(new RecordingRuntime(), member, arguments);

    private static (RuntimeSemanticsEvaluationResult Result, RecordingRuntime Runtime) Call(RecordingRuntime runtime, string member,
        params VBTypedValue[] arguments)
    {
        var symbol = AssertMembers.Single(candidate => candidate.Name == member);
        var passed = arguments
            .Select((argument, index) => symbol.Parameters[index].ResolvedType is VBVariantType ? new VBVariantValue(argument) : argument)
            .Select(argument => argument.RuntimeValue)
            .ToArray();
        var provider = new RDTestLibraryFactory().Create(Substitute.For<IRuntimeSession>(), runtime);
        var request = new ExternalCallRequest(symbol, passed, CallSite);

        Assert.IsTrue(provider.CanDispatch(request), $"Assert.{member} is RDTest's");
        return (provider.Dispatch(request, Substitute.For<IRuntimeSymbolResolver>()), runtime);
    }

    // each check, with arguments it passes on and arguments it fails on.
    public static IEnumerable<object[]> Checks =>
    [
        ["IsTrue", new VBTypedValue[] { new VBBooleanValue(true) }, new VBTypedValue[] { new VBBooleanValue(false) }],
        ["IsFalse", new VBTypedValue[] { new VBBooleanValue(false) }, new VBTypedValue[] { new VBBooleanValue(true) }],
        ["IsNothing", new VBTypedValue[] { VBObjectValue.Nothing }, new VBTypedValue[] { AnObject }],
        ["IsNotNothing", new VBTypedValue[] { AnObject }, new VBTypedValue[] { VBObjectValue.Nothing }],
        ["AreEqual", new VBTypedValue[] { new VBLongValue(42), new VBLongValue(42) }, new VBTypedValue[] { new VBLongValue(42), new VBLongValue(7) }],
        ["AreNotEqual", new VBTypedValue[] { new VBLongValue(42), new VBLongValue(7) }, new VBTypedValue[] { new VBLongValue(42), new VBLongValue(42) }],
        ["AreSame", new VBTypedValue[] { AnObject, AnObject }, new VBTypedValue[] { AnObject, AnotherObject }],
        ["AreNotSame", new VBTypedValue[] { AnObject, AnotherObject }, new VBTypedValue[] { AnObject, AnObject }],
        ["SequenceEquals", new VBTypedValue[] { Array([(1, 3)], 1, 2, 3), Array([(1, 3)], 1, 2, 3) },
            new VBTypedValue[] { Array([(1, 3)], 1, 2, 3), Array([(1, 3)], 1, 9, 3) }],
        ["NotSequenceEquals", new VBTypedValue[] { Array([(1, 3)], 1, 2, 3), Array([(1, 3)], 1, 9, 3) },
            new VBTypedValue[] { Array([(1, 3)], 1, 2, 3), Array([(1, 3)], 1, 2, 3) }],
    ];

    public static string CheckName(System.Reflection.MethodInfo _, object[] data) => (string)data[0];

    [TestMethod]
    [DynamicData(nameof(Checks), DynamicDataDisplayName = nameof(CheckName))]
    public void ACheckThatPasses_ReportsNothing(string member, VBTypedValue[] passing, VBTypedValue[] failing)
    {
        var (result, runtime) = Call(member, passing);

        Assert.IsTrue(result.IsSuccess, "the call returns");
        Assert.IsEmpty(runtime.Reports);
    }

    [TestMethod]
    [DynamicData(nameof(Checks), DynamicDataDisplayName = nameof(CheckName))]
    public void ACheckThatFails_ReportsFailedAtItsCallSite_WithTheAuthorsMessage_AndReturnsSoTheTestGoesOn(string member, VBTypedValue[] passing,
        VBTypedValue[] failing)
    {
        var (result, runtime) = Call(member, [.. failing, new VBStringValue("totals match")]);

        Assert.IsTrue(result.IsSuccess, "a failed check raises no error");
        var report = runtime.Reports.Single();
        Assert.AreEqual(("Failed", CallSite), (report.Kind, report.CallSite));
        StringAssert.Contains(report.Message, "totals match");
        StringAssert.Contains(report.Message, member, "the message names the check");
    }

    [TestMethod]
    public void AreEqual_IsTheRuntimesComparison_OfTheVariantsItWasGiven()
    {
        // as `"a" = "A"` is True in an Option Compare Text module: the runtime compares with the calling module's Option Compare.
        var runtime = new RecordingRuntime { Equality = (_, _) => RuntimeSemanticsEvaluationResult.Success(new VBBooleanValue(true)) };

        Call(runtime, "AreEqual", new VBStringValue("a"), new VBStringValue("A"));

        Assert.IsEmpty(runtime.Reports);
        var (left, right) = runtime.Compared.Single();
        Assert.IsTrue(left is VBVariantValue { TypedValue: VBStringValue { Value: "a" } }
            && right is VBVariantValue { TypedValue: VBStringValue { Value: "A" } }, "the parameters are Variants, compared as two Variants are");
    }

    [TestMethod]
    public void Null_IsNeitherEqualNorNotEqual()
    {
        Assert.AreEqual("Failed", Call("AreEqual", new VBNullValue(), new VBNullValue()).Runtime.Reports.Single().Kind);
        Assert.AreEqual("Failed", Call("AreNotEqual", new VBNullValue(), new VBLongValue(1)).Runtime.Reports.Single().Kind);
    }

    [TestMethod]
    public void ValuesThatDoNotCompare_AreAFailedCheck_NamingTheError_NotAnErrorOfTheTest()
    {
        var (result, runtime) = Call("AreEqual", AnObject, new VBLongValue(1));

        Assert.IsTrue(result.IsSuccess);
        var report = runtime.Reports.Single();
        Assert.AreEqual("Failed", report.Kind);
        StringAssert.Contains(report.Message, "13");
    }

    [TestMethod]
    public void SequenceEquals_FailsOnBoundsThatDiffer_EvenWithTheSameElements()
    {
        var report = Call("SequenceEquals", Array([(1, 3)], 1, 2, 3), Array([(0, 2)], 1, 2, 3)).Runtime.Reports.Single();

        Assert.AreEqual("Failed", report.Kind);
        StringAssert.Contains(report.Message, "1 To 3");
        StringAssert.Contains(report.Message, "0 To 2");
    }

    [TestMethod]
    public void SequenceEquals_ComparesEveryElementOfEveryDimension_AndNamesTheFirstThatDiffers()
    {
        var runtime = new RecordingRuntime();

        Call(runtime, "SequenceEquals", Array([(0, 1), (1, 2)], 1, 2, 3, 4), Array([(0, 1), (1, 2)], 1, 2, 3, 9));

        Assert.HasCount(4, runtime.Compared, "each of the four elements is compared, up to the one that differs");
        StringAssert.Contains(runtime.Reports.Single().Message, "(1, 2)", "the element's subscripts");
    }

    // an array that was never dimensioned has no elements: two of them are equal, with nothing to compare.
    [TestMethod]
    public void SequenceEquals_OfTwoArraysNeverDimensioned_Passes_ComparingNoElement()
    {
        var (result, runtime) = Call("SequenceEquals", Array([]), Array([]));

        Assert.IsTrue(result.IsSuccess, "the call returns");
        Assert.IsEmpty(runtime.Reports);
        Assert.IsEmpty(runtime.Compared);
    }

    [TestMethod]
    public void SequenceEquals_OfValuesThatAreNotArrays_Fails_AsDoesNotSequenceEquals()
    {
        Assert.AreEqual("Failed", Call("SequenceEquals", new VBLongValue(1), new VBLongValue(1)).Runtime.Reports.Single().Kind);
        Assert.AreEqual("Failed", Call("NotSequenceEquals", new VBLongValue(1), new VBLongValue(2)).Runtime.Reports.Single().Kind);
    }

    [TestMethod]
    [DataRow("Fail", "Failed")]
    [DataRow("Inconclusive", "Inconclusive")]
    public void FailAndInconclusive_ReportTheirOutcome_WithTheAuthorsMessage_OrNoneWhenItIsOmitted(string member, string kind)
    {
        CollectionAssert.AreEqual(new[] { (kind, (string?)"not yet") },
            Call(member, new VBStringValue("not yet")).Runtime.Reports.Select(report => (report.Kind, report.Message)).ToArray());
        CollectionAssert.AreEqual(new[] { (kind, (string?)null) },
            Call(member).Runtime.Reports.Select(report => (report.Kind, report.Message)).ToArray(), "the runner says what an outcome with no message is");
    }

    [TestMethod]
    public void Succeed_ReportsPassed()
    {
        Assert.AreEqual("Passed", Call("Succeed").Runtime.Reports.Single().Kind);
    }

    [TestMethod]
    public void TheProvider_AnswersRDTestsAssertOnly()
    {
        var provider = new RDTestLibraryFactory().Create(Substitute.For<IRuntimeSession>(), new RecordingRuntime());
        var isTrue = AssertMembers.Single(member => member.Name == "IsTrue");
        var another = (VBProcedureMemberSymbol)isTrue.With(SymbolProperties.ExternalTarget, "Excel.Assert.IsTrue/method");

        Assert.IsTrue(provider.CanDispatch(new ExternalCallRequest(isTrue, [])));
        Assert.IsFalse(provider.CanDispatch(new ExternalCallRequest(another, [])), "another library's Assert");
    }

    [TestMethod]
    public void TheExtension_ProvidesRDTest_FromAnAssemblyThatReferencesNothingButTheSdk()
    {
        var extension = typeof(UnitTestingExtensionApp).Assembly;

        var library = ProvidedLibraries.Reflect(extension).Single();

        Assert.AreEqual(("RDTest", "RDCore.UnitTesting.Runtime.dll", typeof(RDTestLibraryFactory).FullName), (library.Name, library.Assembly, library.Factory));
        Assert.IsTrue(File.Exists(Path.Combine(AppContext.BaseDirectory, library.Description)), "the description is in the extension's folder");
        CollectionAssert.Contains(UsedPlatformServices.Reflect(extension).ToArray(), PlatformService.NameOf<RunProcedures>());
        var references = typeof(RDTestLibraryFactory).Assembly.GetReferencedAssemblies().Select(reference => reference.Name!).ToArray();
        Assert.IsTrue(references.All(name => name.StartsWith("System", StringComparison.Ordinal) || name.StartsWith("RDCore.SDK", StringComparison.Ordinal)),
            $"the environment host loads the provider alone: {string.Join(", ", references)}");
    }
}

using RDCore.SDK.Extensibility.Annotations;
using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;

namespace RDCore.UnitTesting;

// the test annotations as the platform knows them (ExtensionAnnotationsAttribute): where each is legal, and what it takes. They are legal in standard
// modules only, as test modules are; what each one means is this extension's.
internal sealed class TestAnnotationDeclarations : IAnnotationDeclarations
{
    // the key of each description in AnnotationDescriptions.resx: an annotation's name, or its name and a parameter's (AnnotationSet.KeyOf).
    public const string DescriptionsResource = "RDCore.UnitTesting.AnnotationDescriptions";

    public IReadOnlyList<AnnotationDeclaration> Declarations { get; } =
    [
        new() { Name = TestAnnotations.TestModule, Targets = AnnotationTargets.Module, ModuleKinds = AnnotationModuleKinds.Standard },
        Member(TestAnnotations.TestMethod) with { Parameters = [new() { Name = "Category", Takes = AnnotationArgumentKind.Text, IsOptional = true }] },
        Member(TestAnnotations.ModuleInitialize),
        Member(TestAnnotations.ModuleCleanup),
        Member(TestAnnotations.TestInitialize),
        Member(TestAnnotations.TestCleanup),
        Member(TestAnnotations.IgnoreTest),
        // a row for each annotation: '@TestCase(1, "one") above '@TestCase(2, "two"). A row with no value is one, for a test whose parameters are optional.
        Member(TestAnnotations.TestCase) with
        {
            Repeats = true,
            Parameters = [new() { Name = "Values", Takes = AnnotationArgumentKind.Literal, IsOptional = true, Repeats = true }],
        },
        // a run-time error's code (VBR00013), or its number as a number or a constant expression (13, vbObjectError + 513).
        Member(TestAnnotations.ExpectedError) with { Parameters = [new() { Name = "Error", Takes = AnnotationArgumentKind.ErrorNumber }] },
    ];

    // a run calls a procedure with a role (DiscoveredProcedure.Roles), and no code of the project may: its annotation is an entry point, so that the
    // platform does not report the procedure as never used.
    private static AnnotationDeclaration Member(string name)
        => new()
        {
            Name = name,
            Targets = AnnotationTargets.Member,
            ModuleKinds = AnnotationModuleKinds.Standard,
            IsEntryPoint = DiscoveredProcedure.Roles.Contains(name),
        };
}

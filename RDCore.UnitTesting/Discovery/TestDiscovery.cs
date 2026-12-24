using RDCore.SDK.Extensibility.Annotations;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Model;
using RDCore.SDK.Model.AST;
using RDCore.SDK.Model.AST.Abstract;
using RDCore.SDK.Model.AST.Declarations;
using RDCore.SDK.Model.Source;
using RDCore.SDK.Workspace;
using RDCore.UnitTesting.Protocol;
using System.Collections.Immutable;

namespace RDCore.UnitTesting.Discovery;

// a module that has test annotations: whether '@TestModule makes it a test module, and each of its procedures that a test annotation annotates. Every
// annotation is held as the SDK binds it against its declaration (AnnotationCatalogue.Bind), which is how the editor reads it too: nothing here reads an
// annotation's arguments another way. An annotation that is not valid (text left over after it, an argument missing or of the wrong kind) is never read.
internal sealed record class DiscoveredModule(Uri Uri, string Name, ModuleParseResult Parse, BoundAnnotation? TestModule,
    ImmutableArray<DiscoveredProcedure> Procedures)
{
    public bool IsTestModule => TestModule is not null;

    public IEnumerable<DiscoveredProcedure> Tests => Procedures.Where(procedure => procedure.IsTest);
}

// a procedure and the test annotations above it, in the order they are written.
internal sealed record class DiscoveredProcedure(MemberDeclarationNode Procedure, ImmutableArray<BoundAnnotation> Annotations)
{
    // the annotations that give a procedure a part in its module's run: a test, or the setup or cleanup of the module or of each test.
    public static readonly string[] Roles =
    [
        TestAnnotations.TestMethod, TestAnnotations.ModuleInitialize, TestAnnotations.ModuleCleanup, TestAnnotations.TestInitialize,
        TestAnnotations.TestCleanup,
    ];

    // the annotation of a name, valid or not: a valid one before one that is not.
    public BoundAnnotation? Written(string name) => FirstOf(Annotations, name);

    // the annotation of a name that has its effect: a valid one.
    public BoundAnnotation? InEffect(string name) => Written(name) is { IsValid: true } annotation ? annotation : null;

    // a procedure written as a test stays one when its annotation is not valid: its run says why it fails, and it never drops out of the results.
    public bool IsTest => Written(TestAnnotations.TestMethod) is not null;

    // a test's, and each setup or cleanup annotation that has its effect.
    public IEnumerable<BoundAnnotation> RoleAnnotations => Annotations.Where(annotation => Roles.Any(annotation.Annotation.IsNamed)
        && (annotation.IsValid || annotation.Annotation.IsNamed(TestAnnotations.TestMethod)));

    public IEnumerable<BoundAnnotation> Rows => Annotations.Where(annotation => annotation.Annotation.IsNamed(TestAnnotations.TestCase));

    public IEnumerable<ParameterDeclarationNode> Parameters => Procedure.HeaderChildren.OfType<ParameterDeclarationNode>();

    // where a finding of the procedure itself is reported: its name.
    public SourceRange Range => Procedure.NameRange ?? Procedure.SourceLocation.Range;

    public static BoundAnnotation? FirstOf(IEnumerable<BoundAnnotation> annotations, string name)
        => annotations.Where(annotation => annotation.Annotation.IsNamed(name)).OrderByDescending(annotation => annotation.IsValid).FirstOrDefault();
}

// reads a document's tests from its annotations, through the SDK's binder: the module annotation in the declarations section (or above a block's header),
// the member annotations on the lines directly above each procedure. What the annotations mean is this extension's.
internal static class TestDiscovery
{
    private static readonly string[] MemberAnnotations =
        [.. DiscoveredProcedure.Roles, TestAnnotations.IgnoreTest, TestAnnotations.TestCase, TestAnnotations.ExpectedError];

    // the annotations discovery reads are all this extension's: the catalogue that says what each annotates.
    private static readonly AnnotationCatalogue Catalogue = new([new AnnotationSet { Declarations = [.. new TestAnnotationDeclarations().Declarations] }]);

    // each standard module of the document that has test annotations: the file's own module, the kind the platform says it is, and each block's, its
    // block's kind. A class module, a form's and a document module are never test modules, and the platform reports a test annotation written there: they
    // are not read here.
    public static IEnumerable<DiscoveredModule> Of(ModuleAnalysisContext context)
    {
        var document = new RDCoreDocument(context.Document, context.ParseResult);
        foreach (var uri in document.ModuleUris)
        {
            var kind = context.ParseResult.BlockModules.FirstOrDefault(block => block.Uri == uri)?.Kind ?? context.ModuleKind;
            if (kind is not ModuleType.StdModule)
            {
                continue;
            }

            if (document.ParseOf(uri) is { } parse && document.NameOf(uri) is { } name && Read(uri, name, parse) is { } module)
            {
                yield return module;
            }
        }
    }

    // the module's tests; null for a module with no test annotation.
    public static DiscoveredModule? Read(Uri uri, string name, ModuleParseResult parse)
    {
        if (parse.SyntaxTree is not { } tree)
        {
            return null;
        }

        var testModule = DiscoveredProcedure.FirstOf(Bound(parse.GetModuleAnnotations(Catalogue)), TestAnnotations.TestModule);
        var procedures = tree.Children.OfType<MemberDeclarationNode>()
            .Select(procedure => new DiscoveredProcedure(procedure,
                [.. Bound(parse.GetAnnotations(procedure, Catalogue).Where(annotation => MemberAnnotations.Any(annotation.IsNamed)))]))
            .Where(procedure => procedure.Annotations.Length > 0)
            .ToImmutableArray();
        return testModule is null && procedures.IsEmpty ? null : new DiscoveredModule(uri, name, parse, testModule, procedures);
    }

    // the test annotations among some, each against its declaration; an annotation that is not this extension's is left out.
    private static IEnumerable<BoundAnnotation> Bound(IEnumerable<AnnotationTriviaNode> annotations)
        => annotations.Select(Catalogue.Bind).OfType<BoundAnnotation>();
}

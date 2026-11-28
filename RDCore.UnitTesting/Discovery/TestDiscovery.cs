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

// a module that has test annotations: whether '@TestModule makes it a test module, and each of its procedures that a test annotation annotates.
internal sealed record class DiscoveredModule(Uri Uri, string Name, ModuleParseResult Parse, AnnotationTriviaNode? TestModule,
    ImmutableArray<DiscoveredProcedure> Procedures)
{
    public bool IsTestModule => TestModule is not null;

    public IEnumerable<DiscoveredProcedure> Tests => Procedures.Where(procedure => procedure.IsTest);
}

// a procedure and the test annotations above it, in the order they are written.
internal sealed record class DiscoveredProcedure(MemberDeclarationNode Procedure, ImmutableArray<AnnotationTriviaNode> Annotations)
{
    // the annotations that give a procedure a part in its module's run: a test, or the setup or cleanup of the module or of each test.
    public static readonly string[] Roles =
    [
        TestAnnotations.TestMethod, TestAnnotations.ModuleInitialize, TestAnnotations.ModuleCleanup, TestAnnotations.TestInitialize,
        TestAnnotations.TestCleanup,
    ];

    public AnnotationTriviaNode? Annotation(string name) => Annotations.FirstOrDefault(annotation => annotation.IsNamed(name));

    public bool IsTest => Annotation(TestAnnotations.TestMethod) is not null;

    public IEnumerable<AnnotationTriviaNode> RoleAnnotations => Annotations.Where(annotation => Roles.Any(annotation.IsNamed));

    public IEnumerable<AnnotationTriviaNode> Rows => Annotations.Where(annotation => annotation.IsNamed(TestAnnotations.TestCase));

    public IEnumerable<ParameterDeclarationNode> Parameters => Procedure.HeaderChildren.OfType<ParameterDeclarationNode>();

    // where a finding of the procedure itself is reported: its name.
    public SourceRange Range => Procedure.NameRange ?? Procedure.SourceLocation.Range;
}

// reads a document's tests from its annotations, through the SDK's binder: the module annotation in the declarations section (or above a block's header),
// the member annotations on the lines directly above each procedure. What the annotations mean is this extension's.
internal static class TestDiscovery
{
    private static readonly string[] MemberAnnotations =
        [.. DiscoveredProcedure.Roles, TestAnnotations.IgnoreTest, TestAnnotations.TestCase, TestAnnotations.ExpectedError];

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

        var testModule = parse.GetModuleAnnotations().FirstOrDefault(annotation => annotation.IsNamed(TestAnnotations.TestModule));
        var procedures = tree.Children.OfType<MemberDeclarationNode>()
            .Select(procedure => new DiscoveredProcedure(procedure,
                [.. parse.GetAnnotations(procedure).Where(annotation => MemberAnnotations.Any(annotation.IsNamed))]))
            .Where(procedure => procedure.Annotations.Length > 0)
            .ToImmutableArray();
        return testModule is null && procedures.IsEmpty ? null : new DiscoveredModule(uri, name, parse, testModule, procedures);
    }
}

using RDCore.SDK.Client;
using RDCore.SDK.Extensibility;
using RDCore.SDK.Extensibility.Annotations;
using RDCore.SDK.Server.Configuration;
using RDCore.UnitTesting.Protocol;
using System.Reflection;

namespace RDCore.UnitTesting.Tests;

// what the extension's assembly declares, as `rdc describe-ext` reads it into the manifest: a diagnostics provider of the RDT codes, and the test
// annotations, each described in every language of the platform.
[TestClass]
public sealed class ExtensionDeclarationTests
{
    private static readonly Assembly Extension = typeof(UnitTestingExtensionApp).Assembly;

    private static readonly string[] Names =
    [
        TestAnnotations.TestModule, TestAnnotations.TestMethod, TestAnnotations.ModuleInitialize, TestAnnotations.ModuleCleanup,
        TestAnnotations.TestInitialize, TestAnnotations.TestCleanup, TestAnnotations.IgnoreTest, TestAnnotations.TestCase, TestAnnotations.ExpectedError,
    ];

    [TestMethod]
    public void TheAssembly_DeclaresADiagnosticsProvider_OfTheRDTCodes_AndWhereTheirPagesAre()
    {
        CollectionAssert.Contains(ProvidedCorePlatformCapabilities.Reflect(Extension).ToArray(), nameof(DiagnoseDocument));
        var prefix = Extension.GetCustomAttribute<DiagnosticPrefixAttribute>()!;
        Assert.AreEqual("RDT", prefix.Prefix);
        Assert.AreEqual("https://rubberduck-vba.github.io/RDCore.UnitTesting/diagnostics", prefix.HelpBaseUri);
    }

    // the test protocol, as the language server reads it from the manifest: a client's discover and run requests come here, and each result goes back.
    [TestMethod]
    public void TheAssembly_DeclaresTheTestProtocol_WhichTheLanguageServerRelays()
    {
        var protocol = ProvidedClientRequests.Reflect(Extension).Single();

        Assert.AreEqual(TestRequests.Prefix, protocol.Prefix);
        CollectionAssert.AreEquivalent(new[] { TestRequests.Discover, TestRequests.Run }, protocol.Requests.ToArray());
        CollectionAssert.AreEquivalent(new[] { TestRequests.Result }, protocol.Notifications.ToArray());
        Assert.IsNull(protocol.Refusal(), "a protocol the language server relays");
    }

    [TestMethod]
    public void TheAssembly_DeclaresTheTestAnnotations_EachWellFormed()
    {
        var set = ExtensionAnnotationsAttribute.Read(Extension)!;

        CollectionAssert.AreEquivalent(Names, set.Declarations.Select(annotation => annotation.Name).ToArray());
        Assert.IsTrue(set.Declarations.All(annotation => annotation.IsWellFormed));
    }

    // a test module is a standard module: '@TestModule annotates the module, every other annotation a procedure, and each is legal in a standard module
    // only.
    [TestMethod]
    public void TheTestAnnotations_AreLegal_InAStandardModuleOnly_TestModuleOnTheModule_TheOthersOnAProcedure()
    {
        var catalogue = new AnnotationCatalogue([ExtensionAnnotationsAttribute.Read(Extension)!]);

        CollectionAssert.AreEquivalent(new[] { TestAnnotations.TestModule },
            catalogue.LegalAt(AnnotationTargets.Module, AnnotationModuleKinds.Standard).Select(annotation => annotation.Name).ToArray());
        CollectionAssert.AreEquivalent(Names.Except([TestAnnotations.TestModule]).ToArray(),
            catalogue.LegalAt(AnnotationTargets.Member, AnnotationModuleKinds.Standard).Select(annotation => annotation.Name).ToArray());
        foreach (var kind in new[] { AnnotationModuleKinds.Class, AnnotationModuleKinds.Form, AnnotationModuleKinds.Document })
        {
            Assert.IsFalse(catalogue.LegalAt(AnnotationTargets.Module | AnnotationTargets.Member, kind).Any(), $"{kind}");
        }
    }

    // a test takes a row of arguments for each '@TestCase above it, and a row takes any number of literals; '@TestMethod's category and
    // '@ExpectedError's error are its only other arguments.
    [TestMethod]
    public void TestCase_Repeats_AndTakesLiterals_TestMethodTakesACategory_ExpectedErrorTakesAnError()
    {
        var catalogue = new AnnotationCatalogue([ExtensionAnnotationsAttribute.Read(Extension)!]);

        var testCase = catalogue.Find(TestAnnotations.TestCase)!;
        Assert.IsTrue(testCase.Repeats);
        Assert.AreEqual((AnnotationArgumentKind.Literal, true), (testCase.Parameters.Single().Takes, testCase.Parameters.Single().Repeats));
        Assert.AreEqual((0, null), (testCase.MinArguments, testCase.MaxArguments));
        var category = catalogue.Find(TestAnnotations.TestMethod)!.Parameters.Single();
        Assert.AreEqual((AnnotationArgumentKind.Text, true), (category.Takes, category.IsOptional));
        var error = catalogue.Find(TestAnnotations.ExpectedError)!;
        Assert.AreEqual((1, 1), (error.MinArguments, error.MaxArguments));
        Assert.AreEqual(AnnotationArgumentKind.ErrorNumber, error.Parameters.Single().Takes);
        foreach (var name in Names.Except([TestAnnotations.TestCase, TestAnnotations.TestMethod, TestAnnotations.ExpectedError]))
        {
            Assert.AreEqual(0, catalogue.Find(name)!.Parameters.Length, name);
        }
    }

    // a run calls a test and its module's setup and cleanup: the platform reports none of them as never used, a finding whose fix deletes the procedure.
    // The other annotations give a procedure no part in a run: '@TestCase is read only where '@TestMethod makes a test.
    [TestMethod]
    public void TheAnnotationsOfTheProceduresARunCalls_AreEntryPoints_AndNoOtherIs()
    {
        var declarations = ExtensionAnnotationsAttribute.Read(Extension)!.Declarations;

        CollectionAssert.AreEquivalent(
            new[]
            {
                TestAnnotations.TestMethod, TestAnnotations.ModuleInitialize, TestAnnotations.ModuleCleanup, TestAnnotations.TestInitialize,
                TestAnnotations.TestCleanup,
            },
            declarations.Where(annotation => annotation.IsEntryPoint).Select(annotation => annotation.Name).ToArray());
    }

    // every annotation and every parameter has a description in each language of the platform, and no description names a key the annotations do not
    // have, which the platform would refuse the extension for. A string the French resources lack is read as the English one, so each French description
    // differs from its English one.
    [TestMethod]
    public void EveryAnnotationAndParameter_IsDescribed_InEachLanguage_AndNothingElseIs()
    {
        var set = ExtensionAnnotationsAttribute.Read(Extension)!;
        var keys = set.Declarations
            .SelectMany(annotation => annotation.Parameters
                .Select(parameter => AnnotationSet.KeyOf(annotation, parameter))
                .Prepend(AnnotationSet.KeyOf(annotation)))
            .ToArray();

        CollectionAssert.AreEquivalent(SettingsSchema.Languages.ToArray(), set.Descriptions.Keys.ToArray());
        foreach (var (language, described) in set.Descriptions)
        {
            CollectionAssert.AreEquivalent(keys, described.Keys.ToArray(), language);
            Assert.IsTrue(described.Values.All(text => text.Length > 0), language);
        }
        foreach (var key in keys)
        {
            Assert.AreNotEqual(set.Descriptions["en"][key], set.Descriptions["fr"][key], key);
        }
    }
}

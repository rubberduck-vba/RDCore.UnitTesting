using RDCore.SDK.Client;
using RDCore.SDK.Extensibility;
using RDCore.SDK.Extensibility.Annotations;
using RDCore.SDK.Extensibility.Commands;
using RDCore.SDK.Extensibility.Libraries;
using RDCore.SDK.Server.Configuration;
using RDCore.UnitTesting;
using RDCore.UnitTesting.Diagnostics;
using RDCore.UnitTesting.Protocol;
using RDCore.UnitTesting.Reporting;
using RDCore.UnitTesting.Runtime;

// marks the extension a diagnostics provider: the language server sends it rdcore/diagnostics/document, and `rdc describe-ext` records it.
[assembly: ProvidesCorePlatformClientCapability<DiagnoseDocument>]

// its diagnostics are reported under RDT codes, and each code has a page under RDCore.UnitTesting's documentation.
[assembly: DiagnosticPrefix(TestDiagnostics.Prefix, HelpBaseUri = TestDiagnostics.HelpBaseUri)]

// the test annotations, which `rdc describe-ext` records in the manifest with their descriptions: the platform completes and checks them.
[assembly: ExtensionAnnotations(typeof(TestAnnotationDeclarations), TestAnnotationDeclarations.DescriptionsResource)]

// the RDTest library, described in Symbols/RDTest.json: a project that references it calls Assert, which the environment host runs through the provider of
// RDCore.UnitTesting.Runtime.dll.
[assembly: ProvidesLibrary<RDTestLibraryFactory>("RDTest")]

// the runner opens run sessions of a project and runs its tests in them, through the language server.
[assembly: UsesPlatformService<RunProcedures>]

// `rdc test <workspace>`: the verb's summary is VerbSummaries.resx's "test", in each of the platform's languages. rdc offers the verbs of an extension that
// declares the CliCommand capability; the verb reads the workspace's modules from the language server.
[assembly: ProvidesCliVerb<TestVerb>("test", "RDCore.UnitTesting.VerbSummaries", Workspace = CliVerbWorkspace.FirstArgument)]
[assembly: ProvidesCorePlatformClientCapability<CliCommand>]
[assembly: UsesPlatformService<WorkspaceModules>]

// the platform starts the extension with the pipe it names; started otherwise, it has nothing to do.
if (!SdkCommandLine.IsServerLaunch(args))
{
    Console.Error.WriteLine(UnitTestingResources.NotAServerLaunch);
    return 1;
}

using var extension = new UnitTestingExtensionHost();
return await extension.RunAsync(args);

using RDCore.SDK.Client;
using RDCore.SDK.Extensibility;
using RDCore.SDK.Extensibility.Annotations;
using RDCore.SDK.Server.Configuration;
using RDCore.UnitTesting;
using RDCore.UnitTesting.Protocol;

// marks the extension a diagnostics provider: the language server sends it rdcore/diagnostics/document, and `rdc describe-ext` records it.
[assembly: ProvidesCorePlatformClientCapability<DiagnoseDocument>]

// its diagnostics are reported under RDT codes, and each code has a page under RDCore.UnitTesting's documentation.
[assembly: DiagnosticPrefix(TestDiagnostics.Prefix, HelpBaseUri = TestDiagnostics.HelpBaseUri)]

// the test annotations, which `rdc describe-ext` records in the manifest with their descriptions: the platform completes and checks them.
[assembly: ExtensionAnnotations(typeof(TestAnnotationDeclarations), TestAnnotationDeclarations.DescriptionsResource)]

// the platform starts the extension with the pipe it names; started otherwise, it has nothing to do.
if (!SdkCommandLine.IsServerLaunch(args))
{
    Console.Error.WriteLine(UnitTestingResources.NotAServerLaunch);
    return 1;
}

using var extension = new UnitTestingExtensionHost();
return await extension.RunAsync(args);

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OmniSharp.Extensions.LanguageServer.Protocol.Client.Capabilities;
using OmniSharp.Extensions.LanguageServer.Protocol.Server;
using RDCore.SDK.Client;
using RDCore.SDK.Extensibility;
using RDCore.SDK.Extensibility.Diagnostics;
using RDCore.SDK.Model.Diagnostics;
using RDCore.SDK.Server;
using RDCore.SDK.Server.Configuration;
using RDCore.SDK.Server.Services;
using RDCore.SDK.Server.Services.States;
using RDCore.UnitTesting.Diagnostics;
using RDCore.UnitTesting.Reporting;
using RDCore.UnitTesting.Requests;
using RDCore.UnitTesting.Running;
using System.Reflection;

namespace RDCore.UnitTesting;

// the extension as the platform starts it (SdkCommandLine.IsServerLaunch), over the pipe the platform names.
internal sealed class UnitTestingExtensionHost() : RDCorePlatformServerHost<UnitTestingExtensionApp>();

// the unit testing extension: a diagnostics provider of the RDT codes, which runs its analyzers on each document the language server pushes down.
internal sealed class UnitTestingExtensionApp(
    IOptions<SdkAppOptions> options,
    IServerStateProvider serverStateProvider,
    IHealthCheckService<UnitTestingExtensionApp> healthCheckService,
    ILanguageServerProtocolTransportLayer transportLayer,
    ILogger<UnitTestingExtensionApp> logger)
    : RDCoreServerApp(options, serverStateProvider, healthCheckService, transportLayer, logger)
{
    public override CoreServerComponent PlatformComponent => CoreServerComponent.Extension;

    // the factory links each RDT code to its page: the prefix and the pages' address are the ones the assembly declares, which its manifest records.
    public static DiagnosticFactory Diagnostics { get; } = new()
    {
        DeclaredPrefix = typeof(UnitTestingExtensionApp).Assembly.GetCustomAttribute<DiagnosticPrefixAttribute>(),
    };

    // every analyzer of the extension, which the handler runs on each document.
    public static IReadOnlyList<IModuleAnalyzer> Analyzers { get; } = [new TestShapeAnalyzer(), new TestModuleAnalyzer(), new ExpectedErrorAnalyzer()];

    // the diagnostics, and the test protocol's requests (rdcore/test/), which the language server relays from its client.
    protected override void ConfigureHandlers(IRDCoreLSPHandlerConfigurationBuilder builder)
        => builder.WithHandler<AnalyzerDiagnosticsHandler>().WithHandler<DiscoverTestsHandler>().WithHandler<RunTestsHandler>();

    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ICoreDiagnosticsFactory>(Diagnostics);
        // what `rdc test` and the test protocol's requests send the language server, over the connection's facade; a run's results go the same way.
        services.AddScoped<IPlatformRequests, LanguageServerRequests>();
        services.AddScoped<ITestResultSink, LanguageServerResults>();
        foreach (var analyzer in Analyzers)
        {
            services.AddSingleton(analyzer);
        }
    }

    protected override void Dispose(bool disposing)
    {
    }

    protected override void RegisterServerCapabilities(ILanguageServer server, ClientCapabilities clientCapabilities)
    {
    }
}

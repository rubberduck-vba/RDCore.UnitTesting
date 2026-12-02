namespace RDCore.UnitTesting.Protocol;

/// <summary>
/// The methods of the test protocol, which a client of the platform's language server sends to find and run a workspace's tests. The language server
/// relays them to RDCore.UnitTesting, and relays the extension's notifications back to the client.
/// </summary>
/// <remarks>
/// Every record of the protocol is plain JSON with camel-case member names: strings, numbers, booleans, arrays and objects, enums as their numbers. A
/// client reads and writes them with any JSON serializer. A method sent to a platform without the extension is answered with <em>Method not found</em>
/// (-32601).
/// </remarks>
public static class TestRequests
{
    /// <summary>
    /// The prefix of every method of the protocol: <c>rdcore/test/</c>.
    /// </summary>
    public const string Prefix = "rdcore/test/";

    /// <summary>
    /// Request: the tests of the workspace's projects (<see cref="TestDiscoverParams"/>, answered with a <see cref="TestDiscoveryResult"/>). It runs
    /// nothing.
    /// </summary>
    public const string Discover = Prefix + "discover";

    /// <summary>
    /// Request: runs tests of the workspace (<see cref="TestRunParams"/>, answered with a <see cref="TestRunSummary"/> once the run has ended). Each
    /// result is sent as it comes, as a <see cref="Result"/> notification. Cancelling the request ends the run: the results sent before stand, and the
    /// request is answered with <em>Request cancelled</em> (-32800).
    /// </summary>
    public const string Run = Prefix + "run";

    /// <summary>
    /// Notification, from the extension to the client: the result of one run of a test (<see cref="TestResultParams"/>), during a
    /// <see cref="Run"/> request.
    /// </summary>
    public const string Result = Prefix + "result";
}

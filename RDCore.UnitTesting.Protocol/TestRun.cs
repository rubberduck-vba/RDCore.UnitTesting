namespace RDCore.UnitTesting.Protocol;

/// <summary>
/// Parameters of <c>rdcore/test/run</c> (<see cref="TestRequests.Run"/>): which tests to run.
/// </summary>
public record class TestRunParams
{
    /// <summary>
    /// The run's identity, which the client chooses: each <see cref="TestResultParams"/> of the run, and its <see cref="TestRunSummary"/>, carry it.
    /// </summary>
    public string RunId { get; init; } = string.Empty;

    /// <summary>
    /// The tests to run: each test that any of the selections names, once, in the order of the workspace. Empty runs every test of the workspace.
    /// </summary>
    public IReadOnlyList<TestSelection> Tests { get; init; } = [];
}

/// <summary>
/// Tests a <c>rdcore/test/run</c> request runs: a project, a module of it, a test of the module, or a row of the test. A member that is null does not
/// narrow the selection.
/// </summary>
public record class TestSelection
{
    /// <summary>
    /// The project, by the address of its <c>.rdproj</c> (<see cref="TestProjectInfo.ProjectFile"/>), or null for every project.
    /// </summary>
    public string? ProjectFile { get; init; }

    /// <summary>
    /// The module, by its name, or null for every test module of the projects selected.
    /// </summary>
    public string? Module { get; init; }

    /// <summary>
    /// The test, by its procedure's name, or null for every test of the modules selected.
    /// </summary>
    public string? Test { get; init; }

    /// <summary>
    /// The <c>'@TestCase</c> row, by its index (<see cref="TestRowInfo.Row"/>), or null for every run of the tests selected.
    /// </summary>
    public int? Row { get; init; }
}

/// <summary>
/// Notification of <c>rdcore/test/result</c> (<see cref="TestRequests.Result"/>): the result of one run of a test, sent as the run ends.
/// </summary>
public record class TestResultParams
{
    /// <summary>
    /// The run it is a result of (<see cref="TestRunParams.RunId"/>).
    /// </summary>
    public string RunId { get; init; } = string.Empty;

    /// <summary>
    /// The project of the test, by the address of its <c>.rdproj</c>.
    /// </summary>
    public string ProjectFile { get; init; } = string.Empty;

    /// <summary>
    /// The test's module.
    /// </summary>
    public string Module { get; init; } = string.Empty;

    /// <summary>
    /// The address of the test module's source file.
    /// </summary>
    public string ModuleUri { get; init; } = string.Empty;

    /// <summary>
    /// The test's procedure.
    /// </summary>
    public string Test { get; init; } = string.Empty;

    /// <summary>
    /// The <c>'@TestCase</c> row this run is, or null for a test with no rows.
    /// </summary>
    public int? Row { get; init; }

    /// <summary>
    /// How a report names the run: the test's name, or the row's (<see cref="TestRowInfo.DisplayName"/>).
    /// </summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// The test's category, or null.
    /// </summary>
    public string? Category { get; init; }

    /// <summary>
    /// The run's outcome.
    /// </summary>
    public TestOutcome Outcome { get; init; }

    /// <summary>
    /// Why a failed run failed; <see cref="FailureKind.None"/> for one that did not fail.
    /// </summary>
    public FailureKind Failure { get; init; }

    /// <summary>
    /// What the failed or inconclusive run said: an <c>Assert</c>'s message, or the error's, in the platform's language. Null when it said nothing.
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// The run-time error that failed the run, or 0.
    /// </summary>
    public int ErrorNumber { get; init; }

    /// <summary>
    /// Where the run failed, or was found inconclusive: the line of the <c>Assert</c> call, or of the error. Null when nothing located it.
    /// </summary>
    public TestLocation? Location { get; init; }

    /// <summary>
    /// How long the test's procedure ran, in milliseconds.
    /// </summary>
    public long DurationMilliseconds { get; init; }

    /// <summary>
    /// What the run printed (<c>Debug.Print</c>), a line each.
    /// </summary>
    public IReadOnlyList<string> Output { get; init; } = [];
}

/// <summary>
/// A line of a module's source: where a test failed. It is not always the test's own module: an error raised in a procedure the test called is located
/// in that procedure's module.
/// </summary>
public record class TestLocation
{
    /// <summary>
    /// The module's name.
    /// </summary>
    public string Module { get; init; } = string.Empty;

    /// <summary>
    /// The address of the module's source file, or null when the module is not one of the project's files.
    /// </summary>
    public string? Uri { get; init; }

    /// <summary>
    /// The line, zero-based.
    /// </summary>
    public int Line { get; init; }
}

/// <summary>
/// The answer to <c>rdcore/test/run</c> (<see cref="TestRequests.Run"/>): how the run's results add up.
/// </summary>
public record class TestRunSummary
{
    /// <summary>
    /// The run (<see cref="TestRunParams.RunId"/>).
    /// </summary>
    public string RunId { get; init; } = string.Empty;

    /// <summary>
    /// The runs that passed.
    /// </summary>
    public int Passed { get; init; }

    /// <summary>
    /// The runs that failed.
    /// </summary>
    public int Failed { get; init; }

    /// <summary>
    /// The runs found inconclusive.
    /// </summary>
    public int Inconclusive { get; init; }

    /// <summary>
    /// The ignored tests' runs.
    /// </summary>
    public int Ignored { get; init; }

    /// <summary>
    /// How many <c>rdcore/test/result</c> notifications the run sent: a client may handle this answer before the last of them, and waits for this many.
    /// </summary>
    public int ResultCount { get; init; }
}

/// <summary>
/// The outcome of a run of a test.
/// </summary>
public enum TestOutcome
{
    /// <summary>
    /// The run completed, and no <c>Assert</c> failed.
    /// </summary>
    Passed = 1,

    /// <summary>
    /// An <c>Assert</c> failed, or the run did not complete as the test expects: an unhandled run-time error, an <c>'@ExpectedError</c> that was not raised,
    /// a setup or cleanup procedure that failed.
    /// </summary>
    Failed = 2,

    /// <summary>
    /// <c>Assert.Inconclusive</c> said so, and no <c>Assert</c> failed.
    /// </summary>
    Inconclusive = 3,

    /// <summary>
    /// <c>'@IgnoreTest</c> kept the test from running.
    /// </summary>
    Ignored = 4,
}

/// <summary>
/// Why a run of a test failed.
/// </summary>
public enum FailureKind
{
    /// <summary>
    /// It did not fail.
    /// </summary>
    None = 0,

    /// <summary>
    /// An <c>Assert</c> said so.
    /// </summary>
    Assert = 1,

    /// <summary>
    /// The run raised an error the test does not expect, or did not raise the one it expects: an error of the test, of its setup or of its cleanup.
    /// </summary>
    Error = 2,
}

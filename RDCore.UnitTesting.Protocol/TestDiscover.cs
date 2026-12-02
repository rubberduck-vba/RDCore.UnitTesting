namespace RDCore.UnitTesting.Protocol;

/// <summary>
/// Parameters of <c>rdcore/test/discover</c> (<see cref="TestRequests.Discover"/>): the tests of every project of the workspace.
/// </summary>
public record class TestDiscoverParams;

/// <summary>
/// The answer to <c>rdcore/test/discover</c> (<see cref="TestRequests.Discover"/>): the workspace's projects, in the workspace's order, each with its test
/// modules.
/// </summary>
public record class TestDiscoveryResult
{
    /// <summary>
    /// The projects of the workspace. A project with no test module is listed, with no modules.
    /// </summary>
    public IReadOnlyList<TestProjectInfo> Projects { get; init; } = [];
}

/// <summary>
/// A project of the workspace and its test modules.
/// </summary>
public record class TestProjectInfo
{
    /// <summary>
    /// The project's name, as its <c>.rdproj</c> names it.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The address of the project's <c>.rdproj</c>: what a <see cref="TestSelection"/> names the project by.
    /// </summary>
    public string ProjectFile { get; init; } = string.Empty;

    /// <summary>
    /// The project's test modules, in the project's order: the standard modules with <c>'@TestModule</c> that declare a test.
    /// </summary>
    public IReadOnlyList<TestModuleInfo> Modules { get; init; } = [];
}

/// <summary>
/// A test module and its tests.
/// </summary>
public record class TestModuleInfo
{
    /// <summary>
    /// The module's name.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The address of the module's source file.
    /// </summary>
    public string Uri { get; init; } = string.Empty;

    /// <summary>
    /// The module's tests, in the order they are written, which is the order they run in.
    /// </summary>
    public IReadOnlyList<TestInfo> Tests { get; init; } = [];
}

/// <summary>
/// A test: a procedure with <c>'@TestMethod</c>.
/// </summary>
public record class TestInfo
{
    /// <summary>
    /// The procedure's name.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The category its <c>'@TestMethod</c> annotation gives it, or null when it gives none.
    /// </summary>
    public string? Category { get; init; }

    /// <summary>
    /// Whether <c>'@IgnoreTest</c> keeps it from running: a run reports it as <see cref="TestOutcome.Ignored"/>.
    /// </summary>
    public bool IsIgnored { get; init; }

    /// <summary>
    /// Where the procedure's name is in its module's source.
    /// </summary>
    public TestRange Range { get; init; } = new();

    /// <summary>
    /// Its <c>'@TestCase</c> rows, each a run of its own, in the order they are written. Empty for a test that runs once, with no argument.
    /// </summary>
    public IReadOnlyList<TestRowInfo> Rows { get; init; } = [];
}

/// <summary>
/// A <c>'@TestCase</c> row of a test.
/// </summary>
public record class TestRowInfo
{
    /// <summary>
    /// The row's index among its test's rows, from 0.
    /// </summary>
    public int Row { get; init; }

    /// <summary>
    /// How a report names the row's run: the test's name and the row's values, <c>Divide(6, 3)</c>.
    /// </summary>
    public string DisplayName { get; init; } = string.Empty;
}

/// <summary>
/// A range of a module's source, as the Language Server Protocol counts it: zero-based lines and characters, the end exclusive.
/// </summary>
public record class TestRange
{
    /// <summary>
    /// The line the range starts on.
    /// </summary>
    public int StartLine { get; init; }

    /// <summary>
    /// The character of <see cref="StartLine"/> the range starts at.
    /// </summary>
    public int StartCharacter { get; init; }

    /// <summary>
    /// The line the range ends on.
    /// </summary>
    public int EndLine { get; init; }

    /// <summary>
    /// The character of <see cref="EndLine"/> the range ends before.
    /// </summary>
    public int EndCharacter { get; init; }
}

namespace RDCore.UnitTesting.Protocol;

/// <summary>
/// The names of the comment annotations that make an RD-VBA standard module a test module, and its procedures its tests and their setup and cleanup.
/// </summary>
/// <remarks>
/// They are RD-VBA comment annotations (<strong>RD-VBAL §3.0.1.1</strong>): to MS-VBA they are comments. <see cref="TestModule"/> is a module
/// annotation, written in the module's declarations section; the others are member annotations, written on the lines directly above a procedure. Names
/// compare without regard to case, as RD-VBA names do.
/// </remarks>
public static class TestAnnotations
{
    /// <summary>
    /// The module annotation that makes a standard module a test module: <c>'@TestModule</c>. Its tests run in a session of their own.
    /// </summary>
    public const string TestModule = "TestModule";

    /// <summary>
    /// The member annotation that makes a <c>Sub</c> of a test module a test: <c>'@TestMethod("Category")</c>. Its optional argument is the test's
    /// category.
    /// </summary>
    public const string TestMethod = "TestMethod";

    /// <summary>
    /// The member annotation of the <c>Sub</c> that runs once, before the first test of its module: <c>'@ModuleInitialize</c>.
    /// </summary>
    public const string ModuleInitialize = "ModuleInitialize";

    /// <summary>
    /// The member annotation of the <c>Sub</c> that runs once, after the last test of its module: <c>'@ModuleCleanup</c>.
    /// </summary>
    public const string ModuleCleanup = "ModuleCleanup";

    /// <summary>
    /// The member annotation of the <c>Sub</c> that runs before each test of its module: <c>'@TestInitialize</c>.
    /// </summary>
    public const string TestInitialize = "TestInitialize";

    /// <summary>
    /// The member annotation of the <c>Sub</c> that runs after each test of its module, whatever the test's outcome: <c>'@TestCleanup</c>.
    /// </summary>
    public const string TestCleanup = "TestCleanup";

    /// <summary>
    /// The member annotation that keeps a test from running: <c>'@IgnoreTest</c>. The test is found, and its outcome is Ignored.
    /// </summary>
    public const string IgnoreTest = "IgnoreTest";

    /// <summary>
    /// The member annotation of a row of arguments of a test that takes parameters: <c>'@TestCase(1, "one")</c>. The test runs once for each of its
    /// rows, each row with its own outcome.
    /// </summary>
    public const string TestCase = "TestCase";

    /// <summary>
    /// The member annotation of the run-time error a test passes by raising: <c>'@ExpectedError VBR00013</c>. Its argument is a run-time error's
    /// diagnostic code, whose digits are the error's number, or the error's number itself, as a number or a constant expression
    /// (<c>vbObjectError + 513</c>).
    /// </summary>
    public const string ExpectedError = "ExpectedError";
}

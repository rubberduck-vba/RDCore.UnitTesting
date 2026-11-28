using RDCore.SDK.Extensibility.Diagnostics;

namespace RDCore.UnitTesting.Protocol;

/// <summary>
/// The diagnostics RDCore.UnitTesting reports of the tests a module declares, under its own prefix (<see cref="Prefix"/>). Each code has a page under
/// <see cref="HelpBaseUri"/>.
/// </summary>
public static class TestDiagnostics
{
    /// <summary>
    /// The prefix of RDCore.UnitTesting's diagnostic codes: <c>RDT</c>.
    /// </summary>
    public const string Prefix = "RDT";

    /// <summary>
    /// The address of the pages of RDCore.UnitTesting's diagnostics: the page of a code is <c>&lt;HelpBaseUri&gt;/&lt;code&gt;.html</c>, its code in
    /// lowercase.
    /// </summary>
    public const string HelpBaseUri = "https://rubberduck-vba.github.io/RDCore.UnitTesting/diagnostics";

    /// <summary>
    /// <c>RDT00001</c>: a <c>Function</c> or a <c>Property</c> annotated as a test, or as a module's setup or cleanup. Only a <c>Sub</c> runs as one.
    /// </summary>
    public static RDCoreDiagnosticCode TestIsNotASub { get; } = new(Prefix, 1);

    /// <summary>
    /// <c>RDT00002</c>: a test that takes a required parameter and has no <c>'@TestCase</c> row to take its arguments from.
    /// </summary>
    public static RDCoreDiagnosticCode TestParametersWithoutRows { get; } = new(Prefix, 2);

    /// <summary>
    /// <c>RDT00003</c>: a <c>'@TestCase</c> row with fewer values than its test's required parameters, or more values than its test has parameters.
    /// </summary>
    public static RDCoreDiagnosticCode TestCaseArity { get; } = new(Prefix, 3);

    /// <summary>
    /// <c>RDT00004</c>: a procedure annotated as a test, or as a module's setup or cleanup, in a module that has no <c>'@TestModule</c>.
    /// </summary>
    public static RDCoreDiagnosticCode TestOutsideTestModule { get; } = new(Prefix, 4);

    /// <summary>
    /// <c>RDT00005</c>: two or more procedures of one module annotated with the same setup or cleanup annotation (<c>'@ModuleInitialize</c>,
    /// <c>'@ModuleCleanup</c>, <c>'@TestInitialize</c>, <c>'@TestCleanup</c>).
    /// </summary>
    public static RDCoreDiagnosticCode SeveralSetupProcedures { get; } = new(Prefix, 5);

    /// <summary>
    /// <c>RDT00006</c>: <c>'@ExpectedError</c> on a procedure that is not a test.
    /// </summary>
    public static RDCoreDiagnosticCode ExpectedErrorNotOnATest { get; } = new(Prefix, 6);

    /// <summary>
    /// <c>RDT00007</c>: an <c>'@ExpectedError</c> argument written as a diagnostic code that is not the code of a run-time error: <c>VBR</c> and five
    /// digits.
    /// </summary>
    public static RDCoreDiagnosticCode ExpectedErrorNotARuntimeErrorCode { get; } = new(Prefix, 7);

    /// <summary>
    /// <c>RDT00008</c>: a test with <c>'@ExpectedError</c> whose own <c>On Error GoTo</c> or <c>On Error Resume Next</c> handles the error before the
    /// test's run can see it.
    /// </summary>
    public static RDCoreDiagnosticCode ExpectedErrorHandled { get; } = new(Prefix, 8);
}

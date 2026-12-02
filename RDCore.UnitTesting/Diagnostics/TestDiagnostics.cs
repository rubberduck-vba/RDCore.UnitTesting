using RDCore.SDK.Extensibility.Diagnostics;

namespace RDCore.UnitTesting.Diagnostics;

// the diagnostics the extension reports of the tests a module declares, under its own prefix; each code has a page under HelpBaseUri, at
// <HelpBaseUri>/<code in lowercase>.html.
internal static class TestDiagnostics
{
    public const string Prefix = "RDT";

    public const string HelpBaseUri = "https://rubberduck-vba.github.io/RDCore.UnitTesting/diagnostics";

    // a Function or a Property annotated as a test, or as a module's setup or cleanup: only a Sub runs as one.
    public static RDCoreDiagnosticCode TestIsNotASub { get; } = new(Prefix, 1);

    // a test that takes a required parameter and has no '@TestCase row to take its arguments from.
    public static RDCoreDiagnosticCode TestParametersWithoutRows { get; } = new(Prefix, 2);

    // a '@TestCase row with fewer values than its test's required parameters, or more values than its test has parameters.
    public static RDCoreDiagnosticCode TestCaseArity { get; } = new(Prefix, 3);

    // a procedure annotated as a test, or as a module's setup or cleanup, in a module that has no '@TestModule.
    public static RDCoreDiagnosticCode TestOutsideTestModule { get; } = new(Prefix, 4);

    // two or more procedures of one module with the same setup or cleanup annotation.
    public static RDCoreDiagnosticCode SeveralSetupProcedures { get; } = new(Prefix, 5);

    // '@ExpectedError on a procedure that is not a test.
    public static RDCoreDiagnosticCode ExpectedErrorNotOnATest { get; } = new(Prefix, 6);

    // an '@ExpectedError argument written as a diagnostic code that is not a run-time error's: VBR and five digits.
    public static RDCoreDiagnosticCode ExpectedErrorNotARuntimeErrorCode { get; } = new(Prefix, 7);

    // a test with '@ExpectedError whose own On Error GoTo or On Error Resume Next handles the error before the test's run can see it.
    public static RDCoreDiagnosticCode ExpectedErrorHandled { get; } = new(Prefix, 8);

    // a Private or Friend procedure annotated as a test, or as a module's setup or cleanup: a test run calls it from outside its module.
    public static RDCoreDiagnosticCode TestIsNotPublic { get; } = new(Prefix, 9);
}

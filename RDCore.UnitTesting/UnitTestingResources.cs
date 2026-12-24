using System.Globalization;
using System.Resources;

namespace RDCore.UnitTesting;

// the strings of UnitTestingResources.resx, in the language of the user interface (UnitTestingResources.fr.resx for French).
internal static class UnitTestingResources
{
    private static readonly ResourceManager Strings = new("RDCore.UnitTesting.UnitTestingResources", typeof(UnitTestingResources).Assembly);

    private static string Get(string name) => Strings.GetString(name, CultureInfo.CurrentUICulture) ?? name;

    public static string NotAServerLaunch => Get(nameof(NotAServerLaunch));
    public static string TestIsNotASub_Message => Get(nameof(TestIsNotASub_Message));
    public static string TestIsNotPublic_Message => Get(nameof(TestIsNotPublic_Message));
    public static string TestIsNotPublic_Fix => Get(nameof(TestIsNotPublic_Fix));
    public static string TestParametersWithoutRows_Message => Get(nameof(TestParametersWithoutRows_Message));
    public static string TestCaseArity_TooFew => Get(nameof(TestCaseArity_TooFew));
    public static string TestCaseArity_TooMany => Get(nameof(TestCaseArity_TooMany));
    public static string TestOutsideTestModule_Message => Get(nameof(TestOutsideTestModule_Message));
    public static string SeveralSetupProcedures_Message => Get(nameof(SeveralSetupProcedures_Message));
    public static string ExpectedErrorNotOnATest_Message => Get(nameof(ExpectedErrorNotOnATest_Message));
    public static string ExpectedErrorNotARuntimeErrorCode_Message => Get(nameof(ExpectedErrorNotARuntimeErrorCode_Message));
    public static string ExpectedErrorHandled_Message => Get(nameof(ExpectedErrorHandled_Message));

    // the culture a result's message is formatted in: the user interface's, as its text is.
    public static CultureInfo Culture => CultureInfo.CurrentUICulture;

    public static string Run_RowValueNotALiteral => Get(nameof(Run_RowValueNotALiteral));
    public static string Run_TextAfterAnnotation => Get(nameof(Run_TextAfterAnnotation));
    public static string Run_AnnotationArgumentMissing => Get(nameof(Run_AnnotationArgumentMissing));
    public static string Run_AnnotationArgumentOfTheWrongKind => Get(nameof(Run_AnnotationArgumentOfTheWrongKind));
    public static string Run_AssertFailed => Get(nameof(Run_AssertFailed));
    public static string Run_Inconclusive => Get(nameof(Run_Inconclusive));
    public static string Run_Error => Get(nameof(Run_Error));
    public static string Run_ExpectedErrorNotRaised => Get(nameof(Run_ExpectedErrorNotRaised));
    public static string Run_ExpectedOtherError => Get(nameof(Run_ExpectedOtherError));
    public static string Run_ExpectedErrorNotRead => Get(nameof(Run_ExpectedErrorNotRead));
    public static string Run_Ended => Get(nameof(Run_Ended));
    public static string Run_DidNotRun => Get(nameof(Run_DidNotRun));
    public static string Run_ProcedureFailed => Get(nameof(Run_ProcedureFailed));
    public static string Run_ProcedureDidNotRun => Get(nameof(Run_ProcedureDidNotRun));

    public static string Args_NoWorkspace => Get(nameof(Args_NoWorkspace));
    public static string Args_Unexpected => Get(nameof(Args_Unexpected));
    public static string Args_ReportNeedsFormatAndPath => Get(nameof(Args_ReportNeedsFormatAndPath));
    public static string Args_UnknownReport => Get(nameof(Args_UnknownReport));
}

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
    public static string TestParametersWithoutRows_Message => Get(nameof(TestParametersWithoutRows_Message));
    public static string TestCaseArity_TooFew => Get(nameof(TestCaseArity_TooFew));
    public static string TestCaseArity_TooMany => Get(nameof(TestCaseArity_TooMany));
    public static string TestOutsideTestModule_Message => Get(nameof(TestOutsideTestModule_Message));
    public static string SeveralSetupProcedures_Message => Get(nameof(SeveralSetupProcedures_Message));
    public static string ExpectedErrorNotOnATest_Message => Get(nameof(ExpectedErrorNotOnATest_Message));
    public static string ExpectedErrorNotARuntimeErrorCode_Message => Get(nameof(ExpectedErrorNotARuntimeErrorCode_Message));
    public static string ExpectedErrorHandled_Message => Get(nameof(ExpectedErrorHandled_Message));
}

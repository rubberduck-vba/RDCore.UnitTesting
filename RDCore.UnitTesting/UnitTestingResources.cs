using System.Globalization;
using System.Resources;

namespace RDCore.UnitTesting;

// the strings of UnitTestingResources.resx, in the language of the user interface (UnitTestingResources.fr.resx for French).
internal static class UnitTestingResources
{
    private static readonly ResourceManager Strings = new("RDCore.UnitTesting.UnitTestingResources", typeof(UnitTestingResources).Assembly);

    private static string Get(string name) => Strings.GetString(name, CultureInfo.CurrentUICulture) ?? name;

    public static string NotAServerLaunch => Get(nameof(NotAServerLaunch));
}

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
}

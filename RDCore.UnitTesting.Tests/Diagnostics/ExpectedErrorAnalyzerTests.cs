using RDCore.SDK.Model.AST.Abstract;
using RDCore.UnitTesting.Diagnostics;
using RDCore.UnitTesting.Protocol;
using static RDCore.UnitTesting.Tests.TestModules;

namespace RDCore.UnitTesting.Tests.Diagnostics;

// what keeps an '@ExpectedError from meaning what it says: it is not on a test (RDT00006); its argument is written as a code that is not a run-time error's
// (RDT00007); the test handles the error itself (RDT00008, a fact). Each module is '@TestModule on line 0, then the procedure's annotations from line 2.
[TestClass]
public sealed class ExpectedErrorAnalyzerTests
{
    private static readonly ExpectedErrorAnalyzer Analyzer = new();

    private static readonly string NotOnATest = TestDiagnostics.ExpectedErrorNotOnATest.ToString();
    private static readonly string NotACode = TestDiagnostics.ExpectedErrorNotARuntimeErrorCode.ToString();
    private static readonly string Handled = TestDiagnostics.ExpectedErrorHandled.ToString();

    private static TestModules Module() => new TestModules().Annotate(TestAnnotations.TestModule).Blank();

    [TestMethod]
    public void ExpectedErrorOnAProcedureThatIsNotATest_IsReportedAtTheAnnotation()
    {
        var module = Module().Annotate(TestAnnotations.TestInitialize).Annotate(TestAnnotations.ExpectedError, Name("VBR00013")).Procedure("Setup");

        CollectionAssert.AreEqual(new[] { (NotOnATest, 3) }, Findings(Analyzer, module));
    }

    [TestMethod]
    public void ExpectedErrorOnATest_IsNotReported()
    {
        var module = Module().Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.ExpectedError, Name("VBR00013")).Procedure("Divides");

        Assert.IsEmpty(Findings(Analyzer, module));
    }

    // a run-time error's code is VBR and five digits, in any case; a name with a first-party prefix and other digits, or any three letters and five
    // digits, is written as a code that is not one.
    [TestMethod]
    [DataRow("VBR13", true)]
    [DataRow("VBC00013", true)]
    [DataRow("RDC00101", true)]
    [DataRow("ABC00013", true)]
    [DataRow("VBR000013", true)]
    [DataRow("VBR00013", false)]
    [DataRow("vbr00013", false)]
    [DataRow("ERR_DIVISION", false)]
    [DataRow("MyError1", false)]
    [DataRow("ABC13", false)]
    public void ANameWrittenAsACodeThatIsNotARuntimeErrors_IsReported_AConstantsNameIsNot(string name, bool reported)
    {
        var module = Module().Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.ExpectedError, Name(name)).Procedure("Divides");

        CollectionAssert.AreEqual(reported ? new[] { (NotACode, 3) } : [], Findings(Analyzer, module));
    }

    [TestMethod]
    public void ANumber_IsNotReadAsACode()
    {
        var module = Module().Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.ExpectedError, Number(13)).Procedure("Divides");

        Assert.IsEmpty(Findings(Analyzer, module));
    }

    // the test's annotations on lines 2 and 3, its header on line 4, its one statement on line 5.
    [TestMethod]
    public void OnErrorResumeNext_OrOnErrorGoToALabel_InATestThatExpectsAnError_IsReportedAtTheStatement()
    {
        foreach (var handler in new[] { OnErrorResumeNext, OnErrorGoTo(Name("TestFail")), OnErrorGoTo(Number(100)) })
        {
            var module = Module().Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.ExpectedError, Number(13))
                .Procedure("Divides", statements: handler);

            CollectionAssert.AreEqual(new[] { (Handled, 5) }, Findings(Analyzer, module));
        }
    }

    // On Error GoTo 0 and On Error GoTo -1 handle nothing; a test that expects no error may handle what it likes.
    [TestMethod]
    public void OnErrorGoToZeroOrMinusOne_OrAHandlerInATestThatExpectsNoError_IsNotReported()
    {
        foreach (var label in new SyntaxNode[] { Number(0), Number(-1), Negative(1) })
        {
            var module = Module().Annotate(TestAnnotations.TestMethod).Annotate(TestAnnotations.ExpectedError, Number(13))
                .Procedure("Divides", statements: OnErrorGoTo(label));

            Assert.IsEmpty(Findings(Analyzer, module));
        }

        var expectsNone = Module().Annotate(TestAnnotations.TestMethod).Procedure("Divides", statements: OnErrorResumeNext);
        Assert.IsEmpty(Findings(Analyzer, expectsNone));
    }
}

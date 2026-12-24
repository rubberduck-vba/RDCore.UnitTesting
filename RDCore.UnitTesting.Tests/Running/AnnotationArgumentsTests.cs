using RDCore.SDK.Model.AST.Abstract;
using RDCore.UnitTesting.Diagnostics;
using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;
using RDCore.UnitTesting.Running;
using static RDCore.UnitTesting.Tests.TestModules;

namespace RDCore.UnitTesting.Tests.Running;

/// <summary>
/// The run reads each annotation as the SDK binds it against its declaration, which is how the editor reads it: what a test's plan is for each annotation and
/// each way its arguments are written. A comment after a colon never reaches the reader, so it is a row of no kind here.
/// </summary>
[TestClass]
public sealed class AnnotationArgumentsTests
{
    // the annotation as the parser reads each way of writing it.
    private static TestModules Write(TestModules module, string annotation, string written) => written switch
    {
        "" => module.AnnotateWritten(annotation, []),
        "()" => module.AnnotateWritten(annotation, [], parentheses: true),
        "Math" => module.AnnotateWritten(annotation, [Name("Math")]),
        "\"Math\"" => module.AnnotateWritten(annotation, [Text("Math")]),
        "(\"Math\")" => module.AnnotateWritten(annotation, [Text("Math")], parentheses: true),
        "\"Math\", \"more\"" => module.AnnotateWritten(annotation, [Text("Math"), Text("more")]),
        "Math tests" => module.AnnotateWritten(annotation, [Name("Math")], textAfter: true),
        "1" => module.AnnotateWritten(annotation, [Number(1)]),
        "-2" => module.AnnotateWritten(annotation, [Number(-2)]),
        "1, \"a\"" => module.AnnotateWritten(annotation, [Number(1), Text("a")]),
        "1, , 3" => module.AnnotateWritten(annotation, [Number(1), LeftOut(), Number(3)]),
        "2 * 3" => module.AnnotateWritten(annotation, [Times(2, 3)]),
        "1 foo" => module.AnnotateWritten(annotation, [Number(1)], textAfter: true),
        "VBR00013" => module.AnnotateWritten(annotation, [Name("VBR00013")]),
        "13" => module.AnnotateWritten(annotation, [Number(13)]),
        "13, 5" => module.AnnotateWritten(annotation, [Number(13), Number(5)]),
        "\"13\"" => module.AnnotateWritten(annotation, [Text("13")]),
        "VBR00013 type mismatch" => module.AnnotateWritten(annotation, [Name("VBR00013")], textAfter: true),
        _ => throw new ArgumentOutOfRangeException(nameof(written), written, "not a way this table writes"),
    };

    // the plan of a module with one test, T, whose annotation of the name is written so: a setup annotates a procedure of its own.
    private static ModulePlan PlanOf(string annotation, string written)
    {
        var module = new TestModules();
        module = annotation == TestAnnotations.TestModule ? Write(module, annotation, written) : module.Annotate(TestAnnotations.TestModule);
        module.Blank();
        if (IsSetup(annotation))
        {
            Write(module, annotation, written).Procedure("Setup");
        }

        module = annotation == TestAnnotations.TestMethod ? Write(module, annotation, written) : module.Annotate(TestAnnotations.TestMethod);
        if (annotation is TestAnnotations.IgnoreTest or TestAnnotations.TestCase or TestAnnotations.ExpectedError)
        {
            Write(module, annotation, written);
        }

        module.Procedure("T");
        return TestPlans.Of(TestDiscovery.Read(TestModules.File, "M", module.Parse) ?? throw new AssertFailedException("no test module was read"));
    }

    private static bool IsSetup(string annotation) => annotation is TestAnnotations.ModuleInitialize or TestAnnotations.ModuleCleanup
        or TestAnnotations.TestInitialize or TestAnnotations.TestCleanup;

    // what a plan says of its test, in the words of the table.
    private static string Says(ModulePlan plan, string annotation)
    {
        var test = plan.Tests.Single();
        var run = test.Runs.Single();
        string Problem(string format) => string.Format(UnitTestingResources.Culture, format, annotation);
        if (run.Problem is { } problem)
        {
            return problem == Problem(UnitTestingResources.Run_TextAfterAnnotation) ? "fails: text after"
                : problem == Problem(UnitTestingResources.Run_AnnotationArgumentMissing) ? "fails: missing"
                : problem == UnitTestingResources.Run_RowValueNotALiteral ? "fails: not a literal"
                : problem.StartsWith(string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_AnnotationArgumentOfTheWrongKind, annotation, "|").Split('|')[0], StringComparison.Ordinal)
                    ? "fails: wrong kind" : problem;
        }

        return annotation switch
        {
            TestAnnotations.TestMethod => test.Category is { } category ? $"category {category}" : "no category",
            TestAnnotations.IgnoreTest => test.IsIgnored ? "ignored" : "runs",
            TestAnnotations.TestCase => $"row {run.Row}: {string.Join(", ", run.Arguments.Select(argument => $"{argument.TypeName} {argument.Value}"))}",
            TestAnnotations.ExpectedError => test.Expected is { } expected ? $"expects {expected.Number?.ToString() ?? "?"}" : "expects none",
            TestAnnotations.TestModule => "runs",
            _ => plan.ModuleInitialize.Length + plan.ModuleCleanup.Length + plan.TestInitialize.Length + plan.TestCleanup.Length == 1 ? "setup" : "no setup",
        };
    }

    [TestMethod]
    [DataRow(TestAnnotations.TestModule, "", "runs")]
    [DataRow(TestAnnotations.TestModule, "(\"Math\")", "runs")]
    [DataRow(TestAnnotations.TestModule, "Math", "fails: text after")]
    [DataRow(TestAnnotations.TestModule, "Math tests", "fails: text after")]
    [DataRow(TestAnnotations.TestMethod, "", "no category")]
    [DataRow(TestAnnotations.TestMethod, "()", "no category")]
    [DataRow(TestAnnotations.TestMethod, "Math", "category Math")]
    [DataRow(TestAnnotations.TestMethod, "\"Math\"", "category Math")]
    [DataRow(TestAnnotations.TestMethod, "(\"Math\")", "category Math")]
    [DataRow(TestAnnotations.TestMethod, "\"Math\", \"more\"", "category Math")]
    [DataRow(TestAnnotations.TestMethod, "Math tests", "fails: text after")]
    [DataRow(TestAnnotations.TestMethod, "2 * 3", "fails: wrong kind")]
    [DataRow(TestAnnotations.TestMethod, "1", "fails: wrong kind")]
    [DataRow(TestAnnotations.ModuleInitialize, "", "setup")]
    [DataRow(TestAnnotations.ModuleInitialize, "Math", "no setup")]
    [DataRow(TestAnnotations.ModuleCleanup, "Math", "no setup")]
    [DataRow(TestAnnotations.TestInitialize, "(\"Math\")", "setup")]
    [DataRow(TestAnnotations.TestInitialize, "Math tests", "no setup")]
    [DataRow(TestAnnotations.TestCleanup, "Math", "no setup")]
    [DataRow(TestAnnotations.IgnoreTest, "", "ignored")]
    [DataRow(TestAnnotations.IgnoreTest, "(\"Math\")", "ignored")]
    [DataRow(TestAnnotations.IgnoreTest, "Math", "runs")]
    [DataRow(TestAnnotations.IgnoreTest, "\"Math\"", "runs")]
    [DataRow(TestAnnotations.IgnoreTest, "Math tests", "runs")]
    [DataRow(TestAnnotations.TestCase, "", "row 0: ")]
    [DataRow(TestAnnotations.TestCase, "()", "row 0: ")]
    [DataRow(TestAnnotations.TestCase, "1", "row 0: Integer 1")]
    [DataRow(TestAnnotations.TestCase, "-2", "row 0: Integer -2")]
    [DataRow(TestAnnotations.TestCase, "1, \"a\"", "row 0: Integer 1, String a")]
    [DataRow(TestAnnotations.TestCase, "1, , 3", "fails: not a literal")]
    [DataRow(TestAnnotations.TestCase, "2 * 3", "fails: not a literal")]
    [DataRow(TestAnnotations.TestCase, "Math", "fails: not a literal")]
    [DataRow(TestAnnotations.TestCase, "1 foo", "fails: text after")]
    [DataRow(TestAnnotations.TestCase, "Math tests", "fails: text after")]
    [DataRow(TestAnnotations.ExpectedError, "", "fails: missing")]
    [DataRow(TestAnnotations.ExpectedError, "()", "fails: missing")]
    [DataRow(TestAnnotations.ExpectedError, "VBR00013", "expects 13")]
    [DataRow(TestAnnotations.ExpectedError, "13", "expects 13")]
    [DataRow(TestAnnotations.ExpectedError, "13, 5", "expects 13")]
    [DataRow(TestAnnotations.ExpectedError, "2 * 3", "expects ?")]
    [DataRow(TestAnnotations.ExpectedError, "\"13\"", "fails: wrong kind")]
    [DataRow(TestAnnotations.ExpectedError, "VBR00013 type mismatch", "fails: text after")]
    public void ATestsPlan_FollowsWhatItsAnnotationsBindAs(string annotation, string written, string says)
        => Assert.AreEqual(says, Says(PlanOf(annotation, written), annotation));

    // the arity of a row is what its declaration binds: a row that is not valid gives no values to count, and a value left out is a position.
    [TestMethod]
    public void TheArityOfARow_IsCountedOnlyForAValidRow()
    {
        var module = new TestModules().Annotate(TestAnnotations.TestModule).Blank()
            .Annotate(TestAnnotations.TestMethod)
            .AnnotateWritten(TestAnnotations.TestCase, [Number(1), Number(2)], textAfter: true)
            .Annotate(TestAnnotations.TestCase, Number(1), LeftOut(), Number(3))
            .Procedure("Rows", parameters: [Parameter("a")]);

        CollectionAssert.AreEqual(new[] { (TestDiagnostics.TestCaseArity.ToString(), 4) }, Findings(new TestShapeAnalyzer(), module));
    }

    // an annotation with text left over after it has no effect, and nothing else is said of it: the platform says that it has none.
    [TestMethod]
    public void AnAnnotationWithTextAfterIt_IsNotReportedByTheTestAnalyzers()
    {
        var module = new TestModules()
            .AnnotateWritten(TestAnnotations.TestInitialize, [Name("opens")], textAfter: true).Procedure("Setup")
            .AnnotateWritten(TestAnnotations.TestInitialize, [Name("opens")], textAfter: true).Procedure("Other")
            .AnnotateWritten(TestAnnotations.ExpectedError, [Name("VBC00013")], textAfter: true).Procedure("Helper");

        Assert.IsEmpty(Findings(new TestModuleAnalyzer(), module));
        Assert.IsEmpty(Findings(new ExpectedErrorAnalyzer(), module));
    }
}

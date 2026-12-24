using RDCore.UnitTesting.Discovery;
using RDCore.UnitTesting.Protocol;

namespace RDCore.UnitTesting.Tests;

/// <summary>
/// Discovery reads a module's tests from its annotations, binding each as the extension's own annotations say it is legal: '@TestModule annotates a module and
/// the rest annotate members, wherever they are written.
/// </summary>
[TestClass]
public sealed class TestDiscoveryTests
{
    // '@TestModule written right above the first procedure, with the member annotations: no blank line sets the module's apart from the procedure's. The
    // annotation can only annotate a module, so that is whose it is; a reader that does not know it would give it to the procedure.
    [TestMethod]
    public void TheTestModuleAnnotation_RightAboveTheFirstProcedure_IsTheModules_AndTheMemberAnnotationsAreTheProcedures()
    {
        var module = new TestModules()
            .Annotate(TestAnnotations.TestModule)
            .Annotate(TestAnnotations.TestMethod)
            .Annotate(TestAnnotations.IgnoreTest)
            .Procedure("Skipped");

        var discovered = TestDiscovery.Read(TestModules.File, "MathTests", module.Parse);

        Assert.IsNotNull(discovered);
        Assert.IsTrue(discovered.IsTestModule, "'@TestModule is the module's");
        var procedure = discovered.Procedures.Single();
        CollectionAssert.AreEqual(new[] { TestAnnotations.TestMethod, TestAnnotations.IgnoreTest },
            procedure.Annotations.Select(annotation => annotation.Annotation.Name).ToArray());
        Assert.IsTrue(procedure.IsTest);
        Assert.IsNotNull(procedure.InEffect(TestAnnotations.IgnoreTest), "an ignored test is discovered, as ignored");
    }

    // Rubberduck's test module header, '@TestModule then '@Folder("Tests"), and the reverse: '@Folder is not a test annotation, and the catalogue does
    // not declare it, yet the module annotation is the module's whichever comes first, and the method is discovered.
    [TestMethod]
    public void TheTestModuleAnnotation_BesideAFolderAnnotation_IsTheModules_InEitherOrder_AndTheMethodIsDiscovered()
    {
        foreach (var folderFirst in new[] { false, true })
        {
            var module = new TestModules();
            if (folderFirst)
            {
                module.Annotate("Folder", TestModules.Text("Tests")).Annotate(TestAnnotations.TestModule);
            }
            else
            {
                module.Annotate(TestAnnotations.TestModule).Annotate("Folder", TestModules.Text("Tests"));
            }

            var discovered = TestDiscovery.Read(TestModules.File, "MathTests",
                module.Blank().Annotate(TestAnnotations.TestMethod, TestModules.Text("Category")).Procedure("Adds").Parse);

            Assert.IsNotNull(discovered, $"folder first: {folderFirst}");
            Assert.IsTrue(discovered.IsTestModule, $"'@TestModule is the module's, folder first: {folderFirst}");
            Assert.IsTrue(discovered.Procedures.Single().IsTest, $"folder first: {folderFirst}");
        }
    }
}

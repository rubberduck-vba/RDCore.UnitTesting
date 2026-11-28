# RDCore.UnitTesting
<sup>_Ce document est disponible en [français](index.fr.md)_</sup>

> [!NOTE]
> RDCore.UnitTesting is pre-alpha. The extension finds tests and reports the ones that cannot run, but it does not run tests.

---
## What it is

**RDCore.UnitTesting** is the unit testing extension of [RDCore](https://rubberduck-vba.github.io/RDCore/). Comment annotations make a standard module a test module and its procedures its tests, with the procedures that set up and clean up after them.

```vb
'@TestModule
Option Explicit

'@TestMethod("Arithmetic")
Public Sub AddsTwoNumbers()
    Assert.AreEqual 3, 1 + 2
End Sub
```

The annotations are comments to VBA, so the module remains a VBA standard module.

---
## The annotations

|Annotation|On|Meaning|
|---|---|---|
|`'@TestModule`|The module|The module is a test module: its tests run in a session of their own.|
|`'@TestMethod`|A `Sub`|The procedure is a test. Its optional argument is its category.|
|`'@ModuleInitialize`|A `Sub`|Runs once, before the module's first test.|
|`'@ModuleCleanup`|A `Sub`|Runs once, after the module's last test.|
|`'@TestInitialize`|A `Sub`|Runs before each test of the module.|
|`'@TestCleanup`|A `Sub`|Runs after each test of the module, whatever the test's outcome.|
|`'@IgnoreTest`|A test|The test does not run: its outcome is Ignored.|
|`'@TestCase`|A test|A row of arguments: the test runs once for each row.|
|`'@ExpectedError`|A test|The run-time error the test passes by raising, such as `VBR00013`.|

---
## What works

|Part|Status|
|---|---|
|The extension, started by the platform|Works.|
|The annotations: completion and descriptions in the editor|Works in an RDCore platform that loads the extension.|
|Finding tests, and the [diagnostics](diagnostics/rdt00001.md) of a test that cannot run|Works in an RDCore platform that loads the extension.|
|Running tests, `Assert`, `rdc test`|Not implemented.|

---
[ACCUEIL](index.fr.md) • [HOME](index.md) | [RDCore](https://rubberduck-vba.github.io/RDCore/) | 🌐 [rubberduckvba.ca](https://rubberduckvba.ca)

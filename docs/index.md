# RDCore.UnitTesting
<sup>_Ce document est disponible en [français](index.fr.md)_</sup>

![VIVAT CUCUMIS](images/vivat-cucumis-stonecore.png)
<h6 align='center'>V I V A T ❤️ C U C U M I S ™</h6>
<p align='center'><small><a href='https://rubberduckvba.ca'>rubberduckvba.ca</a></small></p>
<hr/>

> [!NOTE]
> RDCore.UnitTesting is an alpha prerelease ([v0.1.2-alpha](https://github.com/rubberduck-vba/RDCore.UnitTesting/releases/tag/v0.1.2-alpha)), for `rdc` v0.6.0-alpha or a later 0.6 release. `rdc test <workspace>` runs a workspace's tests from the command line; the editor runs none.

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

The annotations are comments to VBA, so the module remains a VBA standard module. `Assert` is the module of the `RDTest` library, which the project references (`"References": [ { "Name": "RDTest" } ]` in its `.rdproj`). The runner calls the tests and the setup and cleanup procedures from outside their module, so they are `Public`.

```
rdc test <workspace> [--report junit <path>]
```

`rdc test` writes a line for each test run, then `Passed: n, Failed: n, Skipped: n`, where Skipped counts the ignored and the inconclusive tests. It exits with 0 when no test failed, 1 when one did, and 2 for arguments it does not take. `--report junit` also writes the results as a JUnit XML file.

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

### How an annotation is written

An argument is written after the annotation's name, with or without parentheses: `'@TestMethod Arithmetic` is `'@TestMethod("Arithmetic")`. `'@TestCase` takes a list of values; `'@TestMethod` and `'@ExpectedError` take one argument, and ignore what follows it after a comma. The other annotations take no argument: what follows one of them without parentheses, as in `'@IgnoreTest flaky`, is text after it. A comment after an annotation starts with a colon, as in `'@IgnoreTest : fails on Mondays`. Text after an annotation without the colon leaves the annotation without effect, and the editor reports it ([RDC00425](https://rubberduck-vba.github.io/RDCore/diagnostics/rdc00425.html)).

A run reads the annotations as the editor does:

- When `'@TestModule`, `'@TestMethod`, `'@TestCase` or `'@ExpectedError` cannot be read (text after it, or an argument that is missing or of the wrong kind), the tests it is for do not run. They fail, and say why.
- With text after it, `'@IgnoreTest` does not ignore its test, and a setup or cleanup annotation does not make its procedure run.
- A value of a `'@TestCase` row is a literal. An expression such as `2 * 3`, or the name of a constant, fails its row.

### Known limitations of `'@TestCase`

On RDCore 0.6, some literals do not reach the test as written.

|Value of a row|What happens|Instead|
|---|---|---|
|A date literal, `#2026-01-31#`|The row fails with error 13, Type mismatch.|For a `Date` parameter, write the date as a text, `"2026-01-31"`.|
|`Nothing`|The row fails with error 91.|Write a test of its own that uses `Nothing`.|
|A text written as an ISO date and time, `"2026-01-31T00:00:00"`|The test receives another text, such as `01/31/2026 00:00:00`.|Write a space in place of the `T`, and put the `T` back in the test: `Replace(value, " ", "T")`.|

---
## What works

|Part|Status|
|---|---|
|The extension, started by the platform|Works.|
|The annotations: completion and descriptions in the editor|Works in an RDCore platform that loads the extension.|
|Finding tests, and the [diagnostics](diagnostics/rdt00001.md) of a test that cannot run|Works in an RDCore platform that loads the extension.|
|Running tests with `rdc test`: the run order, `'@TestCase` rows, `'@ExpectedError`, and the JUnit report|Works in an RDCore platform that loads the extension.|
|`Assert`, in the `RDTest` library: its 13 checks, which compare as `=` and `Is` do in the calling module|Works.|
|Running tests from the editor|Not implemented.|

---
[ACCUEIL](index.fr.md) • [HOME](index.md) | [RDCore](https://rubberduck-vba.github.io/RDCore/) | 🌐 [rubberduckvba.ca](https://rubberduckvba.ca)

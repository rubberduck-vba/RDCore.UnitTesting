# RDCore.UnitTesting.Protocol

The test protocol of RDCore.UnitTesting, the unit testing extension of [RDCore](https://github.com/rubberduck-vba/RDCore), a language platform for VBA. A client that works with RD-VBA tests builds on it: an editor, a test explorer, a build that runs tests.

**This is an alpha.** The API will change before 1.0, and a later alpha may break code built against an earlier one.

## What the package holds

| Type | What it is |
|---|---|
| `TestAnnotations` | The names of the comment annotations that make a standard module a test module, and its procedures its tests, their setup and their cleanup: `'@TestModule`, `'@TestMethod`, `'@TestCase`, `'@ExpectedError` and the others. |
| `TestRequests` | The names of the requests a client sends the extension: `rdcore/test/discover` returns the workspace's tests and runs nothing, `rdcore/test/run` runs the tests a selection names, and the `rdcore/test/result` notification carries each test's result as soon as it ends. |
| `TestDiscoveryResult`, `TestRunParams`, `TestResultParams`, `TestRunSummary` | The requests' parameters and results, and the records they hold: each project's test modules and tests, a selection, a test's outcome, message, duration, output and failure location, and the run's summary. Every record is plain JSON with camel-case member names. |

The extension itself runs inside the RDCore platform and is not in the package.

## Getting started

```bash
dotnet add package RDCore.UnitTesting.Protocol --prerelease
```

The package targets .NET 11 (`net11.0`). It has no dependencies.

## Documentation

- [Documentation site](https://rubberduck-vba.github.io/RDCore.UnitTesting/): the extension and its diagnostics.
- [API reference](https://rubberduck-vba.github.io/RDCore.UnitTesting/api/RDCore.UnitTesting.Protocol.html), generated from the package's xmldocs.
- [Source and issues](https://github.com/rubberduck-vba/RDCore.UnitTesting).

## License

MIT. The license text is in the package and in the [repository](https://github.com/rubberduck-vba/RDCore.UnitTesting/blob/main/LICENSE). A French version of the license is available on request. The package's NOTICE.md holds the copyright and trademark notices.

## Contributing

Contributions are open to individuals, under the [CLA](https://github.com/rubberduck-vba/RDCore/blob/main/CLA.md). One signature covers every repository of the RDCore platform.

# RDCore.UnitTesting.Protocol

The test protocol of RDCore.UnitTesting, the unit testing extension of [RDCore](https://github.com/rubberduck-vba/RDCore), a language platform for VBA. A client that works with RD-VBA tests builds on it: an editor, a test explorer, a build that runs tests.

**This is an alpha.** The API will change before 1.0, and a later alpha may break code built against an earlier one.

## What the package holds

| Type | What it is |
|---|---|
| `TestAnnotations` | The names of the comment annotations that make a standard module a test module, and its procedures its tests, their setup and their cleanup: `'@TestModule`, `'@TestMethod`, `'@TestCase`, `'@ExpectedError` and the others. |
| `TestDiagnostics` | The `RDT` diagnostic codes the extension reports for a test that cannot run, and the base address of their help pages. |

The extension itself runs inside the RDCore platform and is not in the package.

## Getting started

```bash
dotnet add package RDCore.UnitTesting.Protocol --prerelease
```

The package targets .NET 11 (`net11.0`). It depends on RDCore.SDK.

## Documentation

- [Documentation site](https://rubberduck-vba.github.io/RDCore.UnitTesting/): the extension and its diagnostics.
- [API reference](https://rubberduck-vba.github.io/RDCore.UnitTesting/api/RDCore.UnitTesting.Protocol.html), generated from the package's xmldocs.
- [Source and issues](https://github.com/rubberduck-vba/RDCore.UnitTesting).

## Licence

MIT. The licence text is in the package and in the [repository](https://github.com/rubberduck-vba/RDCore.UnitTesting/blob/main/LICENSE). A French version of the licence is available on request. The package's NOTICE.md holds the copyright and trademark notices.

## Contributing

Contributions are open to individuals, under the [CLA](https://github.com/rubberduck-vba/RDCore/blob/main/CLA.md). One signature covers every repository of the RDCore platform.

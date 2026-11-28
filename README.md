# RDCore.UnitTesting
<sup>_Ce document est disponible en [français](./README.fr.md)_</sup>

![VIVAT CUCUMIS](./assets/vivat-cucumis-stonecore.png)

RDCore.UnitTesting is the unit testing extension of the [RDCore](https://github.com/rubberduck-vba/RDCore) platform, for RD-VBA code. It is being built to provide:

| Part | Role |
|---|---|
| **Test modules and test methods** | Annotations mark a standard module as a test module and its procedures as tests, with their initialize and cleanup methods. The extension finds them and reports a test that cannot run. |
| **`Assert`** | The object a test checks its results with: `Assert.AreEqual`, `Assert.IsTrue`, `Assert.Fail` and the other members of legacy Rubberduck's `Assert`. |
| **Data rows** | `@TestCase` annotations run one test method once per row of arguments, each row with its own result. |
| **`rdc test`** | Runs a workspace's tests from the command line, prints each outcome, and exits with a code that a build can check. |

The extension runs inside the RDCore platform, beside its language server. It builds against the [RDCore.SDK](https://github.com/rubberduck-vba/RDCore.SDK) package from NuGet. The documentation is on the [RDCore.UnitTesting site](https://rubberduck-vba.github.io/RDCore.UnitTesting/).

## Project status

RDCore.UnitTesting is in **pre-alpha** development. Its test protocol, the RDCore.UnitTesting.Protocol package, is published to [NuGet](https://www.nuget.org/packages/RDCore.UnitTesting.Protocol) as a prerelease from each release tag. The extension starts with the RDCore platform and declares the test annotations, which the platform completes and describes. It finds a module's tests and reports the ones that cannot run, under `RDT` codes. It does not run tests. `PublishExtension.ps1` publishes it into a platform's `Extensions` folder.

[![NuGet](https://img.shields.io/nuget/vpre/RDCore.UnitTesting.Protocol)](https://www.nuget.org/packages/RDCore.UnitTesting.Protocol)
[![Build and Test](https://github.com/rubberduck-vba/RDCore.UnitTesting/actions/workflows/build.yml/badge.svg)](https://github.com/rubberduck-vba/RDCore.UnitTesting/actions/workflows/build.yml)

## Licence

RDCore.UnitTesting is licensed under the **MIT** licence: see [LICENSE](LICENSE) and [NOTICE.md](NOTICE.md).

## Contributions

- Individuals: open, under the [RDCore CLA](https://github.com/rubberduck-vba/RDCore/blob/main/CLA.md). One signature covers every RDCore repository.
- Corporate: planned.

## See also

- [The RDCore.UnitTesting documentation](https://rubberduck-vba.github.io/RDCore.UnitTesting/)
- [RDCore](https://github.com/rubberduck-vba/RDCore): the platform, its runtime and its language server
- [RDCore.SDK](https://github.com/rubberduck-vba/RDCore.SDK): the language model and platform plumbing that every RDCore component and extension builds on

<hr/>
<p align='center'><img alt='Logo™ 9562-7303 Québec inc.' src='./assets/vector-ducky.svg' style='width:200px; align:center;' /></p>
<h6 align='center'>V I V A T ❤️ C U C U M I S ™</h6>
<p align='center' style='font-size:8pt;'>
<small>© Copyright <strong>9562-7303 Québec inc.</strong> (2026)<br/><em>Seul, &quot;Rubberduck&quot; est utilisé pour fins de référence au projet open-source legacy <strong>utilisé publiquement ainsi depuis 2015</strong> et sans lien ni affiliation avec tout tiers détenteur d'une marque semblable dans quelque juridiction que ce soit.<br/>&quot;Rubberduck VBA&quot;, &quot;RDCore&quot; et &quot;VIVAT CUCUMIS&quot; sont des marques de commerce revendiquées par 9562-7303 Québec inc. (en attente); Toutes les marques appartiennent à leur détenteur respectif.<br/>RDCore.UnitTesting n'est pas un produit de Microsoft et n'est pas affilié à Microsoft, ni directement, ni indirectement.</em><br/><br/><em>If used alone, &quot;Rubberduck&quot; is used as a reference to the legacy open-source project <strong>the same way it has been used publicly since 2015</strong> and without any links or affiliation with any third-party trademark holders of a similar trademark in any jurisdiction.<br/>&quot;Rubberduck VBA&quot;, &quot;RDCore&quot; and &quot;VIVAT CUCUMIS&quot; are trademarks claimed by 9562-7303 Québec inc. (pending). All trademarks belong to their respective owners.<br/>RDCore.UnitTesting is not a Microsoft product and is not affiliated with Microsoft, directly or indirectly.</em></small>
</p>

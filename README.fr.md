# RDCore.UnitTesting
<sup>_This document is available in [English](./README.md)_</sup>

![VIVAT CUCUMIS](./assets/vivat-cucumis-stonecore.png)
<h6 align='center'>V I V A T ❤️ C U C U M I S ™</h6>
<p align='center'><small><a href='https://rubberduckvba.ca'>rubberduckvba.ca</a></small></p>
<hr/>

## Aperçu

Ce dépôt est celui de **RDCore.UnitTesting**, l'extension de tests unitaires de la plateforme [RDCore](https://github.com/rubberduck-vba/RDCore), pour le code RD-VBA. Des annotations font d'un module standard un module de test et de ses procédures ses tests; l'extension s'exécute à côté du serveur de langage de la plateforme, découvre les tests d'un module et signale, sous des codes `RDT`, ceux qui ne peuvent pas s'exécuter. `rdc test <workspace>` les exécute, avec le module `Assert` de la bibliothèque `RDTest` de l'extension, et peut écrire un rapport JUnit. Elle s'appuie sur le paquet [RDCore.SDK](https://github.com/rubberduck-vba/RDCore.SDK), et son protocole de test est le paquet RDCore.UnitTesting.Protocol.

[![NuGet](https://img.shields.io/nuget/vpre/RDCore.UnitTesting.Protocol)](https://www.nuget.org/packages/RDCore.UnitTesting.Protocol)
[![Build and Test](https://github.com/rubberduck-vba/RDCore.UnitTesting/actions/workflows/build.yml/badge.svg)](https://github.com/rubberduck-vba/RDCore.UnitTesting/actions/workflows/build.yml)
[![Coverage](https://img.shields.io/endpoint?url=https://raw.githubusercontent.com/rubberduck-vba/RDCore.UnitTesting/badges/coverage.json)](https://github.com/rubberduck-vba/RDCore.UnitTesting/actions/workflows/build.yml)

## Installation

La dernière version est [v0.1.2-alpha](https://github.com/rubberduck-vba/RDCore.UnitTesting/releases/tag/v0.1.2-alpha), une préversion alpha, pour `rdc` v0.6.0-alpha ou une version 0.6 plus récente. L'extension se compile à partir de ses sources à cette étiquette ([Compiler à partir des sources](#compiler-à-partir-des-sources)). À partir de la racine du dépôt, `PublishExtension.ps1` compile l'extension et la publie dans le dossier `Extensions/RDCore.UnitTesting/` d'une plateforme RDCore :

```powershell
./PublishExtension.ps1 -PlatformRoot <dossier de la plateforme>
```

Le dossier de la plateforme est celui qui contient `rdc`, `runtime/` et `Extensions/`. La plateforme charge l'extension quand `RDCore.UnitTesting` est dans sa liste d'autorisation.

Le protocole de test, pour un client qui affiche les tests, est le paquet RDCore.UnitTesting.Protocol sur NuGet :

```powershell
dotnet add package RDCore.UnitTesting.Protocol --prerelease
```

## Compiler à partir des sources

Avec le [SDK .NET 11](https://dotnet.microsoft.com/download/dotnet/11.0), à la racine du dépôt :

```powershell
dotnet build RDCore.UnitTesting.slnx
dotnet test RDCore.UnitTesting.slnx
```

Le paquet RDCore.SDK vient de nuget.org, à la version que fixe `Directory.Build.props` (`RDCoreSdkVersion`). Une compilation sur un paquet qui n'est pas publié passe sa version et sa source, avec `-p:RDCoreSdkVersion` et `-p:RestoreConfigFile`.

## Documentation

- [Aperçu](https://rubberduck-vba.github.io/RDCore.UnitTesting/index.fr.html)
- [Diagnostics](https://rubberduck-vba.github.io/RDCore.UnitTesting/diagnostics/rdt00001.html)
- [API](https://rubberduck-vba.github.io/RDCore.UnitTesting/api/RDCore.UnitTesting.Protocol.html)

## Voir aussi

- [La documentation de RDCore.UnitTesting](https://rubberduck-vba.github.io/RDCore.UnitTesting/index.fr.html)
- [RDCore](https://github.com/rubberduck-vba/RDCore) : la plateforme, son _runtime_ et son serveur de langage
- [RDCore.SDK](https://github.com/rubberduck-vba/RDCore.SDK) : le modèle du langage et l'infrastructure commune sur lesquels reposent chaque composant et chaque extension de RDCore
- [Code de conduite](https://github.com/rubberduck-vba/RDCore/blob/main/CODE_OF_CONDUCT.md)
- [Contribuer](https://github.com/rubberduck-vba/RDCore/blob/main/CONTRIBUTING.md) : ouvert aux individus sous le [CLA de RDCore](https://github.com/rubberduck-vba/RDCore/blob/main/CLA.fr.md), une seule signature pour tous les dépôts de RDCore; les contributions d'entreprises sont prévues

> [!IMPORTANT]
> **Licence :** RDCore.UnitTesting est distribué sous la licence **MIT** ([LICENSE](LICENSE)). Le fichier de licence reproduit le texte officiel, en anglais. Une version française de la licence est disponible sur demande. Les paquets NuGet dont il dépend, dont RDCore.SDK, demeurent sous leurs propres licences : voir [NOTICE.md](NOTICE.md).

<hr/>
<p align='center'><img alt='Logo™ 9562-7303 Québec inc.' src='./assets/vector-ducky.svg' style='width:200px; align:center;' /></p>
<h6 align='center'>V I V A T ❤️ C U C U M I S ™</h6>
<p align='center' style='font-size:8pt;'>
<small>© Copyright <strong>9562-7303 Québec inc.</strong> (2026)<br/><em>Seul, &quot;Rubberduck&quot; est utilisé pour fins de référence au projet open-source legacy <strong>utilisé publiquement ainsi depuis 2015</strong> et sans lien ni affiliation avec tout tiers détenteur d'une marque semblable dans quelque juridiction que ce soit.<br/>&quot;Rubberduck VBA&quot;, &quot;RDCore&quot; et &quot;VIVAT CUCUMIS&quot; sont des marques de commerce revendiquées par 9562-7303 Québec inc. (en attente); Toutes les marques appartiennent à leur détenteur respectif.<br/>RDCore.UnitTesting n'est pas un produit de Microsoft et n'est pas affilié à Microsoft, ni directement, ni indirectement.</em><br/><br/><em>If used alone, &quot;Rubberduck&quot; is used as a reference to the legacy open-source project <strong>the same way it has been used publicly since 2015</strong> and without any links or affiliation with any third-party trademark holders of a similar trademark in any jurisdiction.<br/>&quot;Rubberduck VBA&quot;, &quot;RDCore&quot; and &quot;VIVAT CUCUMIS&quot; are trademarks claimed by 9562-7303 Québec inc. (pending). All trademarks belong to their respective owners.<br/>RDCore.UnitTesting is not a Microsoft product and is not affiliated with Microsoft, directly or indirectly.</em></small>
</p>

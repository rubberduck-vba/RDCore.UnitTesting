# RDCore.UnitTesting
<sup>_This document is available in [English](index.md)_</sup>

> [!NOTE]
> RDCore.UnitTesting est en pré-alpha. L'extension découvre les tests et signale ceux qui ne peuvent pas s'exécuter, mais elle n'exécute pas de tests.

---
## Ce que c'est

**RDCore.UnitTesting** est l'extension de tests unitaires de [RDCore](https://rubberduck-vba.github.io/RDCore/index.fr.html). Des annotations en commentaire font d'un module standard un module de tests et de ses procédures ses tests, avec les procédures qui les préparent et qui nettoient après eux.

```vb
'@TestModule
Option Explicit

'@TestMethod("Arithmetic")
Public Sub AddsTwoNumbers()
    Assert.AreEqual 3, 1 + 2
End Sub
```

Les annotations sont des commentaires pour VBA : le module demeure un module standard VBA.

---
## Les annotations

|Annotation|Sur|Signification|
|---|---|---|
|`'@TestModule`|Le module|Le module est un module de tests : ses tests s'exécutent dans une session qui leur est propre.|
|`'@TestMethod`|Un `Sub`|La procédure est un test. Son argument facultatif est sa catégorie.|
|`'@ModuleInitialize`|Un `Sub`|S'exécute une seule fois, avant le premier test du module.|
|`'@ModuleCleanup`|Un `Sub`|S'exécute une seule fois, après le dernier test du module.|
|`'@TestInitialize`|Un `Sub`|S'exécute avant chaque test du module.|
|`'@TestCleanup`|Un `Sub`|S'exécute après chaque test du module, quel que soit le résultat du test.|
|`'@IgnoreTest`|Un test|Le test ne s'exécute pas : son résultat est Ignoré.|
|`'@TestCase`|Un test|Une rangée d'arguments : le test s'exécute une fois pour chaque rangée.|
|`'@ExpectedError`|Un test|L'erreur d'exécution que le test doit lever pour réussir, comme `VBR00013`.|

---
## Ce qui fonctionne

|Partie|État|
|---|---|
|L'extension, démarrée par la plateforme|Fonctionne.|
|Les annotations : complétion et descriptions dans l'éditeur|Fonctionne dans une plateforme RDCore qui charge l'extension.|
|La découverte des tests, et les [diagnostics](diagnostics/rdt00001.md) d'un test qui ne peut pas s'exécuter|Fonctionne dans une plateforme RDCore qui charge l'extension.|
|L'exécution des tests, `Assert`, `rdc test`|Non implémenté.|

---
[ACCUEIL](index.fr.md) • [HOME](index.md) | [RDCore](https://rubberduck-vba.github.io/RDCore/index.fr.html) | 🌐 [rubberduckvba.ca](https://rubberduckvba.ca)

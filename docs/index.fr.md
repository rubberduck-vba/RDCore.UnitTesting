# RDCore.UnitTesting
<sup>_This document is available in [English](index.md)_</sup>

![VIVAT CUCUMIS](images/vivat-cucumis-stonecore.png)
<h6 align='center'>V I V A T ❤️ C U C U M I S ™</h6>
<p align='center'><small><a href='https://rubberduckvba.ca'>rubberduckvba.ca</a></small></p>
<hr/>

> [!NOTE]
> RDCore.UnitTesting est une préversion alpha ([v0.1.2-alpha](https://github.com/rubberduck-vba/RDCore.UnitTesting/releases/tag/v0.1.2-alpha)), pour `rdc` v0.6.0-alpha ou une version 0.6 plus récente. `rdc test <workspace>` exécute les tests d'un espace de travail à partir de la ligne de commande; l'éditeur n'en exécute aucun.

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

Les annotations sont des commentaires pour VBA : le module demeure un module standard VBA. `Assert` est le module de la bibliothèque `RDTest`, que le projet référence (`"References": [ { "Name": "RDTest" } ]` dans son `.rdproj`). L'exécuteur appelle les tests et les procédures de préparation et de nettoyage de l'extérieur de leur module : ils sont donc `Public`.

```
rdc test <workspace> [--report junit <path>]
```

`rdc test` écrit une ligne pour chaque exécution de test, puis `Passed: n, Failed: n, Skipped: n`, où Skipped compte les tests ignorés et non concluants. Il se termine avec 0 quand aucun test n'a échoué, 1 quand un test a échoué, et 2 pour des arguments qu'il ne prend pas. `--report junit` écrit aussi les résultats dans un fichier XML JUnit.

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

### Comment écrire une annotation

Un argument s'écrit après le nom de l'annotation, avec ou sans parenthèses : `'@TestMethod Arithmetique` équivaut à `'@TestMethod("Arithmetique")`. `'@TestCase` prend une liste de valeurs ; `'@TestMethod` et `'@ExpectedError` prennent un argument, et ignorent ce qui le suit après une virgule. Les autres annotations ne prennent aucun argument : ce qui suit l'une d'elles sans parenthèses, comme dans `'@IgnoreTest flaky`, est un texte après elle. Un commentaire après une annotation commence par un deux-points, comme dans `'@IgnoreTest : échoue le lundi`. Un texte après une annotation sans le deux-points la laisse sans effet, et l'éditeur le signale ([RDC00425](https://rubberduck-vba.github.io/RDCore/diagnostics/rdc00425.html)).

Une exécution lit les annotations comme l'éditeur :

- Quand `'@TestModule`, `'@TestMethod`, `'@TestCase` ou `'@ExpectedError` ne peut pas être lue (un texte après elle, ou un argument absent ou de la mauvaise sorte), les tests qu'elle concerne ne s'exécutent pas. Ils échouent, en disant pourquoi.
- Suivie d'un texte, `'@IgnoreTest` n'ignore pas son test, et une annotation de préparation ou de nettoyage n'exécute pas sa procédure.
- Une valeur d'une rangée `'@TestCase` est un littéral. Une expression comme `2 * 3`, ou le nom d'une constante, fait échouer sa rangée.

### Limitations connues de `'@TestCase`

Sur RDCore 0.6, certains littéraux ne parviennent pas au test tels qu'ils sont écrits.

|Valeur d'une rangée|Ce qui arrive|À la place|
|---|---|---|
|Un littéral de date, `#2026-01-31#`|La rangée échoue avec l'erreur 13, Type mismatch.|Pour un paramètre `Date`, écrire la date comme un texte, `"2026-01-31"`.|
|`Nothing`|La rangée échoue avec l'erreur 91.|Écrire un test distinct qui utilise `Nothing`.|
|Un texte écrit comme une date et une heure ISO, `"2026-01-31T00:00:00"`|Le test reçoit un autre texte, comme `01/31/2026 00:00:00`.|Écrire une espace à la place du `T`, et remettre le `T` dans le test : `Replace(value, " ", "T")`.|

---
## Ce qui fonctionne

|Partie|État|
|---|---|
|L'extension, démarrée par la plateforme|Fonctionne.|
|Les annotations : complétion et descriptions dans l'éditeur|Fonctionne dans une plateforme RDCore qui charge l'extension.|
|La découverte des tests, et les [diagnostics](diagnostics/rdt00001.md) d'un test qui ne peut pas s'exécuter|Fonctionne dans une plateforme RDCore qui charge l'extension.|
|L'exécution des tests avec `rdc test` : l'ordre d'exécution, les rangées `'@TestCase`, `'@ExpectedError` et le rapport JUnit|Fonctionne dans une plateforme RDCore qui charge l'extension.|
|`Assert`, dans la bibliothèque `RDTest` : ses 13 vérifications, qui comparent comme `=` et `Is` dans le module appelant|Fonctionne.|
|L'exécution des tests à partir de l'éditeur|Non implémenté.|

---
[ACCUEIL](index.fr.md) • [HOME](index.md) | [RDCore](https://rubberduck-vba.github.io/RDCore/index.fr.html) | 🌐 [rubberduckvba.ca](https://rubberduckvba.ca)

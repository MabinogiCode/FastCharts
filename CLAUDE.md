# CLAUDE.md

## But
Référence projet pour onboarding dev + agents IA. Version courte, opérationnelle, mise à jour continue.
Mémoire de travail (décisions, baseline de validation) : `.ai/`.

## Produit
FastCharts = bibliothèque .NET de graphiques haute performance (Core + rendu Skia + contrôle WPF), distribuée sur NuGet (MIT).
Promesse KISS : une belle courbe depuis un `Dictionary<double, double>` sans aucune décision à prendre ; la complexité reste opt-in.
Cibles : temps réel, finance, dashboards analytiques. Cap long terme : parité avec les bibliothèques WPF premium.
Feuille de route : `RoadMap.md` (section 11bis = plan de release). Historique : `CHANGELOG.md`.

## Architecture
- `src/FastCharts.Core` (netstandard2.0 + net8.0) : abstractions, modèle (`ChartModel`), séries, axes, tickers, échelles, rééchantillonnage (LTTB), interactions (`IBehavior`), services, thèmes, finance. Aucune dépendance UI/Skia/WPF.
- `src/FastCharts.Rendering.Skia` (netstandard2.0 + net8.0) : dépend de Core + SkiaSharp uniquement. Couches de rendu, `SkiaChartRenderer`, export PNG/SVG.
- `src/FastCharts.Wpf` (net48 + net8.0-windows) : dépend de Core + Rendering.Skia + WPF/ReactiveUI. Contrôle `FastChart`, ViewModels, thèmes XAML. Backend GPU opt-in (`FastChart.UseGpu`, défaut `false`).
- Sens des dépendances : `Wpf -> Rendering.Skia -> Core`. Jamais l'inverse.
- Pipeline de rendu en couches : données -> (transformations optionnelles) -> géométrie -> Skia.
- Extensibilité par petites interfaces : `IBehavior`, `ITicker`, `IAnnotation`, `IResampler`, `IScale`, `ISeries`…
- Services extraits de `ChartModel` : `AxisManagementService`, `LegendSyncService`, `InteractionService`, `BehaviorManager`, `ChartExportService`, `DataRangeCalculatorService`.
- Conteneur IoC interne : `DependencyInjection/SimpleServiceContainer` (pas de dépendance à un conteneur tiers dans Core).
- Source de vérité du zoom/pan : les axes (`ChartModel.Viewport` est une vue sur les axes) ; ne jamais dupliquer l'état de fenêtre visible.
- Axes log : tout calcul data <-> normalisé passe par `AxisCoordinates` (renderer + behaviors).
- Rectangle de tracé : un seul calcul, `PlotLayout` / `PlotArea`.
- Séries thread-safe : `SeriesBase.SyncRoot` protège les données ; événements levés après libération du verrou.

## Projets de la solution
- `src/FastCharts.Core`, `src/FastCharts.Rendering.Skia`, `src/FastCharts.Wpf`
- `tests/FastCharts.Core.Tests` (net8.0), `tests/FastCharts.Tests` (net8.0-windows, intégration/rendu)
- `benchmarks/FastCharts.Benchmarks` (BenchmarkDotNet)
- `demos/DemoApp.Net8`, `demos/DemoApp.Net48`

## Règles de code (obligatoires)
### Langue
- Code, commentaires, XML doc, messages de commit, README/CHANGELOG : anglais.
- Réponses à l'utilisateur et fichiers du harnais (`CLAUDE.md`, `.github/copilot-instructions.md`, `.ai/`) : français.

### Organisation des fichiers
- Un seul type de premier niveau par fichier (class, struct, enum, interface, record, delegate) ; pas de types imbriqués dans un type public. Garde-fou : `check_one_type_per_file.py` (CI job `type-check`).
- Namespace = chemin du dossier : `FastCharts.{Projet}.{Dossier}.{SousDossier}`.
- Fichiers de test nommés d'après la classe testée + suffixe `Tests`.
- Si une classe a des membres d'instance, les méthodes statiques vont dans une classe utilitaire statique séparée.
- Encodage : UTF-8 (conversion faite le 2026-10-05, commit `0cf8e3f`). Ne pas réintroduire de Windows-1252. Les anciens `demos/*.cs` étaient en Windows-1252 : un outil non UTF-8 corrompt ° et accents.

### Style (appliqué par `.editorconfig`, StyleCop, Sonar, `EnforceCodeStyleInBuild`)
- Accolades obligatoires sur toute structure de contrôle, accolade ouvrante sur la ligne suivante (SA1503/SA1520).
- Pas de `#region` (SA1124).
- Pas de `==`/`!=` sur flottants (Sonar S1244) : utiliser `DoubleUtils.AreEqual` / `IsZero` (Core/Utilities).
- Aucun souligné dans les identifiants, tests compris (CA1707 en erreur, `api_surface = all`) : `LineSeriesWithNoPointsShouldBeEmpty`, pas `LineSeries_NoPoints_IsEmpty`. PascalCase public ; champs privés sans préfixe `_`.
- Nullable activé ; ne pas masquer un warning pour le faire taire.
- Chemins chauds (rendu, interactions) : pas de LINQ, pré-allouer, pas de boxing par point.

### Principes
- SOLID, Clean Architecture, Clean Code, KISS. Changements minimaux, cause racine.
- API publique : XML doc, rétrocompatibilité ; tout breaking change = deprecation + guide de migration, sinon `!` dans le type de commit et mention CHANGELOG.
- Cibles de performance : `RoadMap.md` §7 (cibles de rendu et mémoire par volume de données ; l'ancienne ambition « 10M points » des guidelines n'y figure pas). Algorithmes critiques (LTTB, rendu) : tests de performance + benchmark.
- Décisions d'architecture majeures : ADR dans `docs/adr/` (à créer au premier besoin).
- Multi-cible sans compromis : netstandard2.0, net8.0, net48 ; Windows/macOS/Linux pour Core + Skia.
- Toute optimisation de performance : benchmark avant/après (`benchmarks/`), aucun gain annoncé sans mesure.
- Toute fonctionnalité publique : tests + snippet de doc (README / getting-started FR+EN si visible utilisateur).

### Tests
- xUnit + FluentAssertions ; Arrange-Act-Assert.
- Couvrir cas limites : NaN, infinis, séries vides, valeurs extrêmes, ordre non trié.
- Dépendances externes mockées ; pas de test dépendant de l'ordre d'exécution ni d'un état global.
- Nommage des tests : phrase PascalCase décrivant le comportement (`SujetShouldComportement`), sans soulignés.

## Politique warnings build
- `TreatWarningsAsErrors=true` sur toute la solution (`Directory.Build.props` + csproj). Zéro warning de compilation toléré.
- Corriger la cause racine ; pas de désactivation globale d'une règle.
- Exception temporaire autorisée seulement si tracée (code, projet, justification, date de retrait) dans `.ai/DECISIONS.md`.
- Exception actuelle (1) : `S3267` dans Core (pas de LINQ sur les chemins chauds), volontaire. Aucune autre suppression de warning.
- Doc XML (`CS1591`) obligatoire sur tout membre public/protégé : `inheritdoc` pour les implémentations, résumé sobre et exact sinon (décrire le comportement lu dans le code, pas le nom du membre).
- net48 : les facades `System.Buffers`, `System.Numerics.Vectors`, `System.Runtime.CompilerServices.Unsafe` sont épinglées dans `FastCharts.Wpf` (`PrivateAssets=all`) et `DemoApp.Net48` pour éviter MSB3277.

## Dépendances NuGet
- Versions centralisées dans `Directory.Packages.props` (racine) : `PackageReference` sans attribut `Version` dans les `.csproj` (sauf exception validée, via `VersionOverride`). Ajout/mise à jour = modifier ce fichier puis `dotnet restore FastChartsSolution.sln`.
- `NuGet.config` racine : source `nuget.org` explicite, `<clear/>` ; ne pas dépendre des sources de la machine (ex. DevExpress locale absente = restore KO).
- Packages non-dev référencés dans les csproj de `src` : ReactiveUI, System.Reactive, DynamicData, SkiaSharp. Toute nouvelle dépendance de runtime dans Core = décision à valider.
- Avant ajout/mise à jour : `dotnet list FastChartsSolution.sln package --deprecated --vulnerable`.

## Commandes
Depuis la racine, en PowerShell :
```powershell
dotnet restore FastChartsSolution.sln
dotnet build FastChartsSolution.sln -c Release --no-restore -p:EnableWindowsTargeting=true
dotnet test FastChartsSolution.sln -c Release --no-build -p:EnableWindowsTargeting=true
python check_one_type_per_file.py .
```
(Dans Git Bash, `/p:` est mangé par le shell : utiliser `-p:`.)

## Git, CI, release
- CI sur PR et push `main` : `ci.yml` (type-check) ; `dotnet.yml` (restore/build/test Release + couverture).
- Commits : Conventional Commits (`feat`, `fix`, `refactor`, `build`, `docs`, `ci`, `chore`, `!` pour breaking).
- Une PR = un sujet ; ajouts d'API publique dans un commit séparé pour la relecture.
- Release : tag `vX.Y.Z` (stable) ou `vX.Y.Z-beta1` (pré-release) déclenche la publication NuGet ; détail dans `RELEASE_PROCESS.md`. Ne jamais publier ni taguer sans demande explicite.
- Mettre à jour `CHANGELOG.md` (section `Unreleased`) et `RoadMap.md` à chaque fonctionnalité livrée.

## Definition of Done (fonctionnalité)
- [ ] Code dans la bonne couche (Core pur ; Skia = rendu ; Wpf = hôte) ; sens des dépendances respecté.
- [ ] Un type par fichier, namespaces alignés, `check_one_type_per_file.py` vert.
- [ ] Build Release sans warning (`TreatWarningsAsErrors`), toutes cibles.
- [ ] Tests ajoutés (nominal + cas limites) ; suite complète verte.
- [ ] Axes log, axe secondaire et zoom/pan vérifiés si le rendu ou les interactions sont touchés.
- [ ] Benchmark avant/après si impact performance.
- [ ] XML doc des API publiques ; README / getting-started à jour si visible utilisateur.
- [ ] `CHANGELOG.md` + `RoadMap.md` mis à jour ; pas de breaking change non signalé.

## Règles agents IA
- Langue de réponse utilisateur : français.
- Style rédaction : minimaliste, dense, orienté action.
- Avant implémentation : chercher un pattern équivalent dans le code et s'aligner.
- Information manquante ou ambiguë : poser la question à l'utilisateur ; ne jamais compenser par une décision implicite.
- Nouvelle info structurelle/procédurale détectée : proposer un ajout concret (diff/texte prêt à intégrer) à `CLAUDE.md`.
- Gouvernance doc : `CLAUDE.md` et `.github/copilot-instructions.md` ne sont modifiés que sur validation humaine ; `.ai/` est tenu à jour par l'agent (décisions, validations).
- Preuve : distinguer fait statique, risque à mesurer, résultat exécuté. Ne jamais déclarer « fait » ce qui n'a pas été build/testé.
- Priorité : changements minimaux, respect de l'architecture existante, pas de contournement des garde-fous (analyseurs, CI, `check_one_type_per_file.py`).
- Pas de commit, push, tag ni publication sans demande explicite.
- Éditer les `.cs` avec des outils UTF-8 ; vérifier ° et accents après toute modification de `demos/`.

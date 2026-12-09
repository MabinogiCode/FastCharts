# Décisions et mémoire

## Décisions actées — 2026-12-09 (MabinogiCode)

| ID | Décision | Motif / conséquence |
|---|---|---|
| D01 | Harnais = `CLAUDE.md` + `.github/copilot-instructions.md` + `.ai/` complet | Structure en trois pièces : règles, pointeur court, mémoire de travail |
| D02 | Fichiers du harnais en français ; code, commentaires, commits en anglais | Règle « code en anglais » préexistante |
| D03 | `DEVELOPMENT_GUIDELINES.md` fusionné dans `CLAUDE.md` puis supprimé | Une seule source de vérité ; ancien fichier corrompu (`??`) et tâche « immédiate » obsolète. Lien du README mis à jour |
| D04 | `TreatWarningsAsErrors=true` partout | Ancien état : `false` dans `Directory.Build.props` et `benchmarks/` |
| D05 | Gouvernance doc : `CLAUDE.md` et `copilot-instructions.md` modifiés sur validation humaine ; `.ai/` tenu par l'agent | Les règles ne bougent que sur décision humaine |
| D06 | Le fichier d'instructions s'appelle `CLAUDE.md` (pas `AGENTS.md`) | Claude Code lit `CLAUDE.md`. Aucun `AGENTS.md` : en ajouter un d'une ligne si un autre outil l'exige |
| D07 | Tests et identifiants sans soulignés | 416 méthodes de test renommées (`A_B_C` -> `ABC`), 6 méthodes de benchmarks, 3 champs statiques `_palette` -> `Palette`. La règle `.editorconfig` seule ne détectait rien (le `pascal_case` de Roslyn tolère les `_`) : ajout de `CA1707` en erreur, `api_surface = all`. Vérifié avec une méthode sonde (build en échec), puis retirée |
| D08 | Versions NuGet centralisées (`Directory.Packages.props`) | Toutes les versions étaient déjà cohérentes entre projets, aucune modification de version. `System.Reactive 6.*` reste flottant (inchangé) |
| D09 | Suppression de `research/`, `test-nupkg*`, `test-workflow-local/`, `validation-packages/`, `nupkgs/`, `debug_format.exe` | Jamais suivis par Git, uniquement des artefacts (`research/` = 129 Mo de `bin/obj` sans source ; `.nupkg` de test). Suppression définitive, hors historique Git |
| D10 | Dette à corriger avant la v1.5 | Voir D11 à D13 |

## Corrections faites pour D10 (décisions de Claude dans le mandat)

| ID | Décision | Motif |
|---|---|---|
| D11 | Retrait de `IDE0011;SA1503` du `NoWarn` de Core et correction de 36 sites sans accolades (11 fichiers) | Règles déjà en erreur dans `.editorconfig` mais masquées. Correction mécanique, comportement inchangé, tests verts |
| D12 | `S3267` conservé dans `NoWarn` de Core, avec commentaire | Pousse à utiliser LINQ ; en conflit avec la règle « pas de LINQ sur chemins chauds ». 6 sites. Exception volontaire |
| D13 | `CS1591` corrigé (décision du mainteneur après proposition de planifier) : 566 membres documentés dans Core, Rendering.Skia et Wpf, suppression retirée des 3 csproj | Textes écrits d'après la lecture du code ; `inheritdoc` pour les implémentations ; constats de lecture : `NumericTicker.MinorMode` est inutilisé (documenté comme réservé), `Margin` / `IRenderSurface` sont des types sans usage. Fichiers mono-ligne (`AxisPosition`, `IRenderSurface`) et `Wpf/Contracts/LineSeries` reformatés pour pouvoir être documentés |
| D15 | MSB3277 corrigé à la source (pas masqué) | Épinglage de `System.Buffers 4.6.1`, `System.Numerics.Vectors 4.6.1`, `System.Runtime.CompilerServices.Unsafe 6.1.2` : en net48 dans `FastCharts.Wpf` (`PrivateAssets=all`, absents des dépendances du nupkg, vérifié) et dans `DemoApp.Net48`. Solution : 0 avertissement |
| D14 | `NuGet.config` racine (nuget.org seul, `<clear/>`) | `dotnet restore` échouait (NU1301) sur la source machine DevExpress absente. Réversible |

## Questions ouvertes

1. **Ordre de reprise** : v1.5 (heatmap + axe couleur, annotations) ou T-QA-VISUAL d'abord ?
2. Types sans usage relevés pendant la documentation : `Margin` (struct), `IRenderSurface`, `IPainter` / `ITextMeasurer` / `IHitTester` / `IDownsampler` (interfaces vides, extension points réservés), `NumericTicker.MinorMode`. À supprimer (breaking) ou garder ?

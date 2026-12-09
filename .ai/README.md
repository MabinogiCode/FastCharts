# Mémoire FastCharts — harnais et décisions

## Mandat
- 2026-12-09 : mise en place du harnais (`CLAUDE.md`, `.github/copilot-instructions.md`, `.ai/`) sur le modèle de Scage. Demande de Florent, session Claude Code.
- Modèle repris de Scage (`C:\Git\scage`). K-Réa n'a pas de harnais (seulement `.claude`).

## Règles de preuve
- Distinguer fait statique, risque à mesurer et résultat exécuté.
- Aucun gain de performance annoncé sans mesure avant/après (`benchmarks/`).
- Un constat non reproduit est noté comme tel.

## Navigation
- `CLAUDE.md` (racine) : règles, architecture, Definition of Done, règles agents.
- `.github/copilot-instructions.md` : pointeur court vers `CLAUDE.md`.
- DECISIONS.md : décisions de Florent et motifs, questions ouvertes.
- VALIDATION.md : baseline build/tests mesurée, commandes, limites.
- AUDIT.md / CORRECTIONS.md : non créés ; à ouvrir si un audit est lancé (format Scage : constats `A01…` avec statut).

## État vérifié au 2026-12-09
- Build `FastChartsSolution.sln` Release (`--no-incremental`) : 0 erreur, 0 avertissement.
- Tests : 763 verts (Core.Tests 613, Tests 150).
- `check_one_type_per_file.py` : vert.
- Non vérifié : démos lancées, rendu GPU, couverture, pack NuGet, build Debug. Aucun commit fait.

## Reste ouvert
- Voir DECISIONS.md, section « Questions ouvertes ».

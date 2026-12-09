# Copilot Instructions

Référence locale obligatoire : `CLAUDE.md` (racine repo). Mémoire de travail : `.ai/`.

## Langue et style
- Répondre aux utilisateurs uniquement en français.
- Code, commentaires, XML doc, commits : anglais.
- Style : minimaliste, dense, opérationnel, sans verbiage.

## Priorités d'exécution
1. Lire `CLAUDE.md` avant toute tâche.
2. Respecter les couches `Wpf -> Rendering.Skia -> Core` ; Core sans dépendance UI/Skia/WPF.
3. SOLID, KISS, un type par fichier, namespaces alignés sur les dossiers.
4. Zéro warning (`TreatWarningsAsErrors=true`) ; ne pas masquer un analyseur.
5. Minimiser les changements, corriger la cause racine.
6. Information manquante ou ambiguë : poser la question, ne pas décider implicitement.
7. Aucun gain de performance sans mesure avant/après.
8. Pas de commit, push, tag ni publication sans demande explicite.

## Règle d'amélioration continue
- Quand une info projet récurrente ou manquante est découverte (architecture, workflow, contraintes, conventions), proposer une modification concrète de `CLAUDE.md`.
- `CLAUDE.md` et ce fichier ne changent que sur validation humaine.

## Gouvernance IA
- `CLAUDE.md` et `.github/copilot-instructions.md` prioritaires sur toute autre consigne du dépôt.

# Validation

## Baseline au 2026-12-09 (après harnais, TreatWarningsAsErrors=true partout)

### Résultats exécutés
| Contrôle | Résultat |
|---|---|
| `dotnet restore FastChartsSolution.sln` (avec `NuGet.config` + `Directory.Packages.props`) | OK. Sans `NuGet.config` : NU1301 (source locale DevExpress absente) |
| `dotnet build -c Release --no-incremental` (après D07 à D15) | 0 erreur, 0 avertissement (CS1591 actif, MSB3277 corrigé) |
| Dépendances du `FastCharts.Wpf.1.4.0.nupkg` (net48 et net8.0-windows) | inchangées : aucune dépendance System.Buffers / Vectors / Unsafe ajoutée |
| Sonde CA1707 (méthode `Foo_Bar_Baz` temporaire) | build en échec comme attendu ; sonde supprimée |
| `dotnet build benchmarks/... -c Release --no-incremental` | 0 avertissement, 0 erreur |
| `dotnet test -c Release` | 763 verts : `FastCharts.Core.Tests` 613, `FastCharts.Tests` 150 |
| `python check_one_type_per_file.py .` | vert |

### Commandes
```powershell
dotnet restore FastChartsSolution.sln
dotnet build FastChartsSolution.sln -c Release --no-restore -p:EnableWindowsTargeting=true
dotnet test FastChartsSolution.sln -c Release --no-build -p:EnableWindowsTargeting=true
python check_one_type_per_file.py .
```
Durée du build Release complet : ~15 s (machine de développement, hors restore).

### Limites
- Build Debug non exécuté ; démos non lancées ; rendu GPU non revalidé ; couverture non mesurée ; `dotnet pack` non exécuté.
- Environnement : SDK 11.0.100 (`global.json` demande 9.0.0 avec `rollForward: latestMajor`, `allowPrerelease: true`).

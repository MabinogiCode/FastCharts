# GitHub Actions Troubleshooting Guide

This guide helps resolve common issues with FastCharts GitHub Actions workflows.

## 🛠️ Common Issues

### 1. **NuGet Login / Trusted Publishing (OIDC) Fails**

**Problem**: `NuGet/login@v1` fails or returns an empty `NUGET_API_KEY`.

**Solution**:
1. Ensure repository variable `NUGET_USER` is set under **Settings → Secrets and variables → Actions → Variables** (exact NuGet.org username, not your email).
2. Verify the Trusted Publishing policy on [NuGet.org](https://www.nuget.org) matches the workflow exactly:
   - **Repository Owner**: `MabinogiCode`
   - **Repository**: `FastCharts`
   - **Workflow File**: `nuget-publish.yml` (or `nuget-prerelease.yml`) — filename only, no `.github/workflows/`
   - **Environment**: `nuget-production` (or `nuget-prerelease`) — must match the `environment:` key in the YAML
3. Ensure the workflow job grants `id-token: write` under `permissions:`.

### 2. **Package Already Exists on NuGet**

**Problem**: Trying to push a package version that already exists.

**Solution**:
- Workflows pass `--skip-duplicate` to `dotnet nuget push`.
- Bump `<Version>` in the three package `.csproj` files and push a new SemVer tag for new releases.

### 3. **PowerShell Wildcard Expansion in `dotnet nuget push`**

**Problem**: Passing `./nupkg/*.nupkg` directly can behave inconsistently across shells on Windows.

**Solution**:
- Workflows iterate over `Get-ChildItem ./nupkg -Name "*.nupkg"` and push each file explicitly, aggregating any non-zero exit codes.

### 4. **Build Failures on Multiple Target Frameworks**

**Problem**: Building `FastCharts.Wpf` or running cross-platform builds fails on missing targeting packs.

**Solution**:
- Windows workflows pass `/p:EnableWindowsTargeting=true`.
- Linux CI (`build-test-linux` in `.github/workflows/dotnet.yml`) builds and tests `FastCharts.Core`, `FastCharts.Rendering.Skia`, and `FastCharts.Core.Tests` directly.

### 5. **GitHub Release Already Exists When Re-pushing a Tag**

**Problem**: `gh release create` fails if a previous failed run already created a release for the same tag.

**Solution**:
- Delete the partial/draft release in the GitHub Releases UI (or run `gh release delete vX.Y.Z --yes`) before re-pushing the tag.

## 📋 Active Workflows

- `.github/workflows/ci.yml` — enforces one top-level type per `.cs` file (`check_one_type_per_file.py`)
- `.github/workflows/dotnet.yml` — Release build + tests on Windows (full solution + coverage) and Linux (`Core` + `Rendering.Skia`)
- `.github/workflows/nuget-publish.yml` — stable tag (`v*`, excluding pre-releases) & manual release publishing via OIDC Trusted Publishing
- `.github/workflows/nuget-prerelease.yml` — pre-release tag (`v*-alpha*`, `v*-beta*`, `v*-rc*`) publishing via OIDC Trusted Publishing

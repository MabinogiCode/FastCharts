# FastCharts Release Process

## 🚀 Automatic NuGet Release via Git Tags

FastCharts publishes packages to NuGet.org automatically via **OIDC Trusted Publishing** (`NuGet/login@v1`) when a version tag is pushed (or via manual `workflow_dispatch`).

### ✅ Quick Release (Recommended)

1. **Ensure you're on an up-to-date `main` branch:**
   ```bash
   git checkout main
   git pull origin main
   ```

2. **Create and push a version tag:**
   ```bash
   # Stable release (triggers nuget-publish.yml)
   git tag -a v2.0.0 -m "FastCharts v2.0.0"
   git push origin v2.0.0

   # Pre-release (triggers nuget-prerelease.yml)
   git tag -a v2.1.0-beta1 -m "FastCharts v2.1.0-beta1"
   git push origin v2.1.0-beta1
   ```

3. **Done!** GitHub Actions will automatically:
   - Run the full build and test suite (warnings as errors)
   - Pack `FastCharts.Core`, `FastCharts.Rendering.Skia`, and `FastCharts.Wpf` (with `.snupkg` symbols and `EnablePackageValidation`)
   - Obtain a short-lived NuGet API key via OIDC (`NuGet/login@v1`) and push to NuGet.org
   - Create the GitHub Release via `gh release create` and upload package artifacts

### 🔁 Re-pushing a Tag (if a release failed before publishing)

```bash
git tag -d v2.0.0
git push origin :refs/tags/v2.0.0
git tag -a v2.0.0 -m "FastCharts v2.0.0"
git push origin v2.0.0
```

### 🛠️ Local Pack Verification

```bash
dotnet build FastChartsSolution.sln --configuration Release
dotnet test FastChartsSolution.sln --configuration Release --no-build
dotnet pack src/FastCharts.Core/FastCharts.Core.csproj --configuration Release --no-build --output ./nupkg
dotnet pack src/FastCharts.Rendering.Skia/FastCharts.Rendering.Skia.csproj --configuration Release --no-build --output ./nupkg
dotnet pack src/FastCharts.Wpf/FastCharts.Wpf.csproj --configuration Release --no-build --output ./nupkg
```

## 📋 Version Conventions

- `v2.0.0` — Major release (breaking API changes)
- `v2.1.0` — Minor release (backward-compatible features)
- `v2.1.1` — Patch release (bug fixes)
- `v2.1.0-alpha1` / `v2.1.0-beta1` / `v2.1.0-rc1` — Pre-releases

## ⚙️ Setup Requirements (NuGet Trusted Publishing / OIDC)

FastCharts publishes packages using **NuGet.org Trusted Publishing** (`NuGet/login@v1`), with no long-lived `NUGET_API_KEY` secret required:

1. **Configure Trusted Publishing on NuGet.org:**
   - Sign in to [NuGet.org](https://www.nuget.org) → Account Settings → **Trusted Publishing** → **Add a new policy**
   - Create one policy for stable releases:
     - **Repository Owner**: `MabinogiCode`
     - **Repository**: `FastCharts`
     - **Workflow File**: `nuget-publish.yml`
     - **Environment**: `nuget-production`
   - *(Optional)* Create a second policy for pre-releases:
     - **Repository Owner**: `MabinogiCode`
     - **Repository**: `FastCharts`
     - **Workflow File**: `nuget-prerelease.yml`
     - **Environment**: `nuget-prerelease`

2. **Configure GitHub Repository Variable:**
   - Go to repository **Settings → Secrets and variables → Actions → Variables**
   - Add repository variable: `NUGET_USER` = your exact NuGet.org profile username (not your email)

3. **Verify GitHub Environments:**
   - Ensure environments `nuget-production` and `nuget-prerelease` exist under **Settings → Environments** (must match the `Environment` field in your NuGet.org policies)

## 🔍 Troubleshooting

See [GITHUB_ACTIONS_TROUBLESHOOTING.md](GITHUB_ACTIONS_TROUBLESHOOTING.md) for common CI/CD and Trusted Publishing issues.

# CI/CD Pipeline Documentation

## Overview

This repository uses GitHub Actions for continuous integration and deployment. Three workflows automate building, testing, and releasing the Make-It-Offline application.

## Workflows

### 1. Build Workflow (`build.yml`)

**Purpose**: Validates code quality on every push to the main branch.

**Triggers**:
- Push to `main` branch
- Manual dispatch via GitHub Actions UI

**Steps**:
1. Checkout repository code
2. Setup .NET 9 SDK
3. Restore NuGet dependencies
4. Build solution in Release configuration
5. Run tests (gracefully handles no tests)
6. Publish test results

**Badge**: ![Build](https://github.com/meywd/Make-It-Offline/actions/workflows/build.yml/badge.svg)

### 2. Pull Request Checks (`pr.yml`)

**Purpose**: Ensures code quality before merging pull requests.

**Triggers**:
- Pull requests targeting `main` branch

**Steps**:
1. Checkout repository code
2. Setup .NET 9 SDK
3. Restore NuGet dependencies
4. **Check code formatting** with `dotnet format`
5. Build solution in Release configuration
6. Run tests (gracefully handles no tests)
7. Publish test results

**Badge**: ![PR Checks](https://github.com/meywd/Make-It-Offline/actions/workflows/pr.yml/badge.svg)

**Note**: This workflow includes an additional formatting check that the build workflow doesn't have.

### 3. Release Workflow (`release.yml`)

**Purpose**: Automatically creates releases with cross-platform binaries.

**Triggers**:
- Push tags matching `v*` (e.g., `v0.1.0-alpha`, `v1.2.3`)
- Manual dispatch via GitHub Actions UI

**Matrix Build Strategy**:
- Windows x64
- Linux x64
- macOS x64
- macOS ARM64 (Apple Silicon)

**Steps per Platform**:
1. Checkout repository code
2. Setup .NET 9 SDK
3. Restore NuGet dependencies
4. Build solution
5. Publish optimized binary with:
   - Single file output
   - Trimming enabled
   - Compression enabled
6. Create archive:
   - `.zip` for Windows
   - `.tar.gz` for Linux/macOS
7. Upload artifacts

**Release Creation**:
After all platforms build successfully:
1. Download all artifacts
2. Create GitHub release
3. Attach all binaries
4. Auto-detect prerelease (tags containing "alpha" or "beta")
5. Generate release notes from commits

**Badge**: ![Release](https://github.com/meywd/Make-It-Offline/actions/workflows/release.yml/badge.svg)

## Usage

### Running Builds Automatically

Builds run automatically on push to `main`:
```bash
git push origin main
```

### Testing Pull Requests

Create a pull request to `main`, and checks will run automatically:
```bash
git checkout -b feature/my-feature
# Make changes
git push origin feature/my-feature
# Create PR on GitHub
```

### Creating Releases

Create and push a version tag:
```bash
# For alpha release
git tag v0.1.1-alpha
git push origin v0.1.1-alpha

# For beta release
git tag v0.2.0-beta
git push origin v0.2.0-beta

# For stable release
git tag v1.0.0
git push origin v1.0.0
```

The workflow will automatically:
1. Build binaries for all platforms
2. Create a GitHub release
3. Upload binaries as release assets
4. Mark as prerelease if tag contains "alpha" or "beta"

### Manual Workflow Dispatch

All workflows can be triggered manually:
1. Go to **Actions** tab on GitHub
2. Select the workflow
3. Click **Run workflow**
4. Choose the branch and click **Run workflow**

## Binary Artifacts

Release binaries are optimized with:
- **PublishSingleFile**: Single executable file
- **PublishTrimmed**: Removes unused code
- **EnableCompressionInSingleFile**: Compressed for smaller size

### Expected Binary Names

- `MakeItOffline-Windows-x64.zip`
- `MakeItOffline-Linux-x64.tar.gz`
- `MakeItOffline-macOS-x64.tar.gz`
- `MakeItOffline-macOS-arm64.tar.gz`

## Status Badges

The README displays status badges for all workflows:

```markdown
[![Build](https://github.com/meywd/Make-It-Offline/actions/workflows/build.yml/badge.svg)](https://github.com/meywd/Make-It-Offline/actions/workflows/build.yml)
[![PR Checks](https://github.com/meywd/Make-It-Offline/actions/workflows/pr.yml/badge.svg)](https://github.com/meywd/Make-It-Offline/actions/workflows/pr.yml)
[![Release](https://github.com/meywd/Make-It-Offline/actions/workflows/release.yml/badge.svg)](https://github.com/meywd/Make-It-Offline/actions/workflows/release.yml)
```

## Future Enhancements

When tests are added to the project:
- Tests will run automatically in all workflows
- Test results will be published and visible in workflow runs
- Code coverage reports will be available

## Troubleshooting

### Build Failures

If builds fail:
1. Check the Actions tab for detailed logs
2. Review error messages in the failed step
3. Test locally with: `dotnet build`

### Test Failures

Currently, tests continue on error since no test projects exist yet. Once tests are added:
1. Review test output in Actions tab
2. Run tests locally: `dotnet test`

### Release Issues

If releases don't create properly:
1. Ensure tag follows `v*` pattern
2. Check that all platform builds succeeded
3. Verify GitHub token permissions

## Maintenance

### Updating .NET Version

To update to a newer .NET version:
1. Update `dotnet-version` in all three workflow files
2. Update project target framework
3. Test locally before committing

### Adding New Platforms

To add new build targets:
1. Edit `release.yml`
2. Add new matrix entry with:
   - `os`: GitHub runner OS
   - `runtime`: .NET runtime identifier
   - `artifact-name`: Unique artifact name
3. Test with manual workflow dispatch

## Resources

- [GitHub Actions Documentation](https://docs.github.com/en/actions)
- [.NET GitHub Actions](https://docs.github.com/en/actions/automating-builds-and-tests/building-and-testing-net)
- [Avalonia CI Examples](https://docs.avaloniaui.net/docs/deployment/macOS)

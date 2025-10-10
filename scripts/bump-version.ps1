#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Bump version number in project files

.DESCRIPTION
    Updates version numbers across all project files including:
    - .csproj files
    - CHANGELOG.md
    - VERSIONING.md

.PARAMETER VersionType
    Type of version bump: major, minor, patch, or specific version (e.g., "0.2.0-beta")

.EXAMPLE
    .\bump-version.ps1 patch
    # Bumps from 0.1.0 to 0.1.1

.EXAMPLE
    .\bump-version.ps1 minor
    # Bumps from 0.1.0 to 0.2.0

.EXAMPLE
    .\bump-version.ps1 0.2.0-beta
    # Sets version to 0.2.0-beta
#>

param(
    [Parameter(Mandatory = $true)]
    [string]$VersionType
)

# Set error action preference
$ErrorActionPreference = "Stop"

# Get the root directory (parent of scripts directory)
$rootDir = Split-Path -Parent $PSScriptRoot

# Find the main project file
$projectFile = Get-ChildItem -Path "$rootDir\src\MakeItOffline" -Filter "*.csproj" -Recurse | Select-Object -First 1

if (-not $projectFile) {
    Write-Error "Could not find .csproj file"
    exit 1
}

Write-Host "Found project file: $($projectFile.FullName)" -ForegroundColor Green

# Read current version from project file
$projectContent = Get-Content $projectFile.FullName -Raw
if ($projectContent -match '<Version>([^<]+)</Version>') {
    $currentVersion = $matches[1]
    Write-Host "Current version: $currentVersion" -ForegroundColor Cyan
} else {
    Write-Error "Could not find version in project file"
    exit 1
}

# Parse current version
if ($currentVersion -match '^(\d+)\.(\d+)\.(\d+)(-.*)?$') {
    $major = [int]$matches[1]
    $minor = [int]$matches[2]
    $patch = [int]$matches[3]
    $prerelease = $matches[4]
} else {
    Write-Error "Invalid version format: $currentVersion"
    exit 1
}

# Calculate new version
$newVersion = switch ($VersionType.ToLower()) {
    "major" {
        "$($major + 1).0.0"
    }
    "minor" {
        "$major.$($minor + 1).0"
    }
    "patch" {
        "$major.$minor.$($patch + 1)"
    }
    default {
        # Validate custom version format
        if ($VersionType -match '^\d+\.\d+\.\d+(-.*)?$') {
            $VersionType
        } else {
            Write-Error "Invalid version type or format: $VersionType"
            Write-Host "Use: major, minor, patch, or a version like '0.2.0-beta'" -ForegroundColor Yellow
            exit 1
        }
    }
}

Write-Host "New version: $newVersion" -ForegroundColor Green

# Ask for confirmation
$confirmation = Read-Host "Update version from $currentVersion to $newVersion? (y/n)"
if ($confirmation -ne 'y') {
    Write-Host "Version bump cancelled" -ForegroundColor Yellow
    exit 0
}

# Update .csproj file
Write-Host "`nUpdating $($projectFile.Name)..." -ForegroundColor Cyan
$projectContent = $projectContent -replace "<Version>$currentVersion</Version>", "<Version>$newVersion</Version>"
Set-Content -Path $projectFile.FullName -Value $projectContent -NoNewline

# Update VERSIONING.md
$versioningFile = Join-Path $rootDir "VERSIONING.md"
if (Test-Path $versioningFile) {
    Write-Host "Updating VERSIONING.md..." -ForegroundColor Cyan
    $versioningContent = Get-Content $versioningFile -Raw
    $versioningContent = $versioningContent -replace "Current Version\*\*: $currentVersion", "Current Version**: $newVersion"
    $versioningContent = $versioningContent -replace "\*\*Last Updated\*\*: .*", "**Last Updated**: $(Get-Date -Format 'yyyy-MM-dd')"
    Set-Content -Path $versioningFile -Value $versioningContent -NoNewline
}

# Update CHANGELOG.md header if it exists
$changelogFile = Join-Path $rootDir "CHANGELOG.md"
if (Test-Path $changelogFile) {
    Write-Host "Updating CHANGELOG.md..." -ForegroundColor Cyan
    $changelogContent = Get-Content $changelogFile -Raw

    # Add new version header if it doesn't exist
    $versionHeader = "## [$newVersion] - $(Get-Date -Format 'yyyy-MM-dd')"
    if ($changelogContent -notmatch "\[$newVersion\]") {
        # Find the position after the main header
        $headerPattern = "# Changelog\s+"
        if ($changelogContent -match $headerPattern) {
            $changelogContent = $changelogContent -replace $headerPattern, "# Changelog`n`n$versionHeader`n`n### Added`n`n### Changed`n`n### Fixed`n`n"
            Set-Content -Path $changelogFile -Value $changelogContent -NoNewline
        }
    }
}

Write-Host "`n✅ Version bumped successfully!" -ForegroundColor Green
Write-Host "`nNext steps:" -ForegroundColor Yellow
Write-Host "1. Review changes: git diff" -ForegroundColor White
Write-Host "2. Update CHANGELOG.md with release notes" -ForegroundColor White
Write-Host "3. Commit changes: git add . && git commit -m 'chore: bump version to $newVersion'" -ForegroundColor White
Write-Host "4. Create tag: git tag -a v$newVersion -m 'Release v$newVersion'" -ForegroundColor White
Write-Host "5. Push: git push origin main --tags" -ForegroundColor White

# Build Script for Make-It-Offline POCs
# Builds both Avalonia and Tauri implementations in release mode

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Building Make-It-Offline POCs" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

$pocDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$errors = @()

# Build Avalonia POC
Write-Host "1. Building Avalonia + C# POC..." -ForegroundColor Yellow
Write-Host "================================" -ForegroundColor Yellow
$avaloniaDir = Join-Path $pocDir "avalonia-csharp\MakeItOffline.Avalonia"

try {
    Push-Location $avaloniaDir

    Write-Host "Restoring NuGet packages..." -NoNewline
    dotnet restore 2>&1 | Out-Null
    if ($LASTEXITCODE -eq 0) {
        Write-Host " OK" -ForegroundColor Green
    } else {
        Write-Host " FAILED" -ForegroundColor Red
        $errors += "Avalonia NuGet restore failed"
    }

    Write-Host "Building Release configuration..." -NoNewline
    dotnet build -c Release 2>&1 | Out-Null
    if ($LASTEXITCODE -eq 0) {
        Write-Host " OK" -ForegroundColor Green
    } else {
        Write-Host " FAILED" -ForegroundColor Red
        $errors += "Avalonia build failed"
    }

    Write-Host "Publishing optimized build..." -NoNewline
    dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=true -p:EnableCompressionInSingleFile=true 2>&1 | Out-Null

    if ($LASTEXITCODE -eq 0) {
        Write-Host " OK" -ForegroundColor Green
        $exePath = Join-Path $avaloniaDir "bin\Release\net9.0\win-x64\publish\MakeItOffline.Avalonia.exe"
        if (Test-Path $exePath) {
            $fileSize = [math]::Round((Get-Item $exePath).Length / 1MB, 2)
            Write-Host "  Binary size: $fileSize MB" -ForegroundColor Gray
            Write-Host "  Path: $exePath" -ForegroundColor Gray
        }
    } else {
        Write-Host " FAILED" -ForegroundColor Red
        $errors += "Avalonia publish failed"
    }

    Pop-Location
    Write-Host ""
} catch {
    Write-Host " FAILED" -ForegroundColor Red
    Write-Host "Error: $_" -ForegroundColor Red
    $errors += "Avalonia build exception: $_"
    Pop-Location
    Write-Host ""
}

# Build Tauri POC
Write-Host "2. Building Tauri + Rust POC..." -ForegroundColor Yellow
Write-Host "===============================" -ForegroundColor Yellow
$tauriDir = Join-Path $pocDir "tauri-rust"

try {
    Push-Location $tauriDir

    Write-Host "Installing npm dependencies..." -NoNewline
    npm install 2>&1 | Out-Null
    if ($LASTEXITCODE -eq 0) {
        Write-Host " OK" -ForegroundColor Green
    } else {
        Write-Host " FAILED" -ForegroundColor Red
        $errors += "npm install failed"
    }

    Write-Host "Building Tauri app (this may take a while)..." -NoNewline
    npm run build 2>&1 | Out-Null

    if ($LASTEXITCODE -eq 0) {
        Write-Host " OK" -ForegroundColor Green
        $exePath = Join-Path $tauriDir "src-tauri\target\release\app.exe"
        if (Test-Path $exePath) {
            $fileSize = [math]::Round((Get-Item $exePath).Length / 1MB, 2)
            Write-Host "  Binary size: $fileSize MB" -ForegroundColor Gray
            Write-Host "  Path: $exePath" -ForegroundColor Gray
        }
    } else {
        Write-Host " FAILED" -ForegroundColor Red
        $errors += "Tauri build failed"
    }

    Pop-Location
    Write-Host ""
} catch {
    Write-Host " FAILED" -ForegroundColor Red
    Write-Host "Error: $_" -ForegroundColor Red
    $errors += "Tauri build exception: $_"
    Pop-Location
    Write-Host ""
}

# Summary
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Build Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

if ($errors.Count -eq 0) {
    Write-Host "[SUCCESS] All builds completed successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Next step: Run benchmark.ps1 to compare performance" -ForegroundColor Yellow
    Write-Host "  .\benchmark.ps1" -ForegroundColor Gray
} else {
    Write-Host "[ERROR] Build completed with errors:" -ForegroundColor Red
    foreach ($error in $errors) {
        Write-Host "  - $error" -ForegroundColor Red
    }
    Write-Host ""
    Write-Host "Please fix the errors and try again." -ForegroundColor Yellow
}

Write-Host ""

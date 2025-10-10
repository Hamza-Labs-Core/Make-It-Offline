# Benchmark Script for Make-It-Offline POCs
# Measures startup time and memory usage for both Avalonia and Tauri implementations

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Make-It-Offline POC Benchmark" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Function to measure startup time and memory
function Measure-AppPerformance {
    param(
        [string]$AppName,
        [string]$AppPath,
        [int]$Iterations = 3
    )

    Write-Host "Benchmarking $AppName" -ForegroundColor Yellow
    Write-Host "Path: $AppPath"
    Write-Host "Iterations: $Iterations"
    Write-Host ""

    if (-not (Test-Path $AppPath)) {
        Write-Host "[ERROR] Application not found at: $AppPath" -ForegroundColor Red
        Write-Host "Please build the application first." -ForegroundColor Red
        Write-Host ""
        return
    }

    $startupTimes = @()
    $memoryUsages = @()

    for ($i = 1; $i -le $Iterations; $i++) {
        Write-Host "Run $i/$Iterations..." -NoNewline

        # Measure startup time
        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()

        # Start the process
        $process = Start-Process -FilePath $AppPath -PassThru -WindowStyle Minimized

        # Wait for main window to be created (indicates app is ready)
        $timeout = 10000 # 10 seconds timeout
        $elapsed = 0
        $interval = 100 # Check every 100ms

        while ($elapsed -lt $timeout) {
            if ($process.MainWindowHandle -ne 0) {
                break
            }
            Start-Sleep -Milliseconds $interval
            $elapsed += $interval
        }

        $stopwatch.Stop()
        $startupTime = $stopwatch.ElapsedMilliseconds

        # Wait a bit for memory to stabilize
        Start-Sleep -Seconds 2

        # Get memory usage (working set in MB)
        $process.Refresh()
        $memoryMB = [math]::Round($process.WorkingSet64 / 1MB, 2)

        # Store results
        $startupTimes += $startupTime
        $memoryUsages += $memoryMB

        Write-Host " Startup: $($startupTime)ms, Memory: $($memoryMB)MB" -ForegroundColor Green

        # Kill the process
        Stop-Process -Id $process.Id -Force
        Start-Sleep -Seconds 1
    }

    # Calculate averages
    $avgStartup = [math]::Round(($startupTimes | Measure-Object -Average).Average, 0)
    $avgMemory = [math]::Round(($memoryUsages | Measure-Object -Average).Average, 2)
    $minStartup = ($startupTimes | Measure-Object -Minimum).Minimum
    $maxStartup = ($startupTimes | Measure-Object -Maximum).Maximum
    $minMemory = [math]::Round(($memoryUsages | Measure-Object -Minimum).Minimum, 2)
    $maxMemory = [math]::Round(($memoryUsages | Measure-Object -Maximum).Maximum, 2)

    Write-Host ""
    Write-Host "Results for ${AppName}:" -ForegroundColor Cyan
    Write-Host "  Startup Time:" -ForegroundColor White
    Write-Host "    Average: $avgStartup ms" -ForegroundColor White
    Write-Host "    Min: $minStartup ms, Max: $maxStartup ms" -ForegroundColor Gray
    Write-Host "  Memory Usage:" -ForegroundColor White
    Write-Host "    Average: $avgMemory MB" -ForegroundColor White
    Write-Host "    Min: $minMemory MB, Max: $maxMemory MB" -ForegroundColor Gray
    Write-Host ""

    return @{
        Name = $AppName
        AvgStartup = $avgStartup
        MinStartup = $minStartup
        MaxStartup = $maxStartup
        AvgMemory = $avgMemory
        MinMemory = $minMemory
        MaxMemory = $maxMemory
    }
}

# Get the POC directory
$pocDir = Split-Path -Parent $MyInvocation.MyCommand.Path

# Benchmark Avalonia
Write-Host "1. Avalonia + C# POC" -ForegroundColor Magenta
Write-Host "===================" -ForegroundColor Magenta
$avaloniaPath = Join-Path $pocDir "avalonia-csharp\MakeItOffline.Avalonia\bin\Release\net9.0\win-x64\publish\MakeItOffline.Avalonia.exe"
$avaloniaResults = Measure-AppPerformance -AppName "Avalonia" -AppPath $avaloniaPath -Iterations 3

# Benchmark Tauri
Write-Host "2. Tauri + Rust POC" -ForegroundColor Magenta
Write-Host "===================" -ForegroundColor Magenta
$tauriPath = Join-Path $pocDir "tauri-rust\src-tauri\target\release\app.exe"
$tauriResults = Measure-AppPerformance -AppName "Tauri" -AppPath $tauriPath -Iterations 3

# Comparison
if ($avaloniaResults -and $tauriResults) {
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host "Comparison Summary" -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host ""

    # Create comparison table
    $comparison = @(
        [PSCustomObject]@{
            Metric = "Startup Time (avg)"
            Avalonia = "$($avaloniaResults.AvgStartup) ms"
            Tauri = "$($tauriResults.AvgStartup) ms"
            Winner = if ($tauriResults.AvgStartup -lt $avaloniaResults.AvgStartup) { "Tauri" } else { "Avalonia" }
        },
        [PSCustomObject]@{
            Metric = "Startup Time (min)"
            Avalonia = "$($avaloniaResults.MinStartup) ms"
            Tauri = "$($tauriResults.MinStartup) ms"
            Winner = if ($tauriResults.MinStartup -lt $avaloniaResults.MinStartup) { "Tauri" } else { "Avalonia" }
        },
        [PSCustomObject]@{
            Metric = "Memory Usage (avg)"
            Avalonia = "$($avaloniaResults.AvgMemory) MB"
            Tauri = "$($tauriResults.AvgMemory) MB"
            Winner = if ($tauriResults.AvgMemory -lt $avaloniaResults.AvgMemory) { "Tauri" } else { "Avalonia" }
        },
        [PSCustomObject]@{
            Metric = "Memory Usage (min)"
            Avalonia = "$($avaloniaResults.MinMemory) MB"
            Tauri = "$($tauriResults.MinMemory) MB"
            Winner = if ($tauriResults.MinMemory -lt $avaloniaResults.MinMemory) { "Tauri" } else { "Avalonia" }
        }
    )

    $comparison | Format-Table -AutoSize

    Write-Host ""
    Write-Host "Performance Targets:" -ForegroundColor Yellow
    Write-Host "  [OK] Startup Time less than 2000ms" -ForegroundColor Green
    Write-Host "  [OK] Memory Usage less than 200MB" -ForegroundColor Green
    Write-Host ""

    # Check if targets are met
    Write-Host "Target Achievement:" -ForegroundColor Yellow

    $startupTarget = 2000
    $memoryTarget = 200

    if ($avaloniaResults.AvgStartup -lt $startupTarget) {
        Write-Host "  [PASS] Avalonia meets startup target ($($avaloniaResults.AvgStartup)ms is less than ${startupTarget}ms)" -ForegroundColor Green
    } else {
        Write-Host "  [FAIL] Avalonia exceeds startup target ($($avaloniaResults.AvgStartup)ms is greater than ${startupTarget}ms)" -ForegroundColor Red
    }

    if ($avaloniaResults.AvgMemory -lt $memoryTarget) {
        Write-Host "  [PASS] Avalonia meets memory target ($($avaloniaResults.AvgMemory)MB is less than ${memoryTarget}MB)" -ForegroundColor Green
    } else {
        Write-Host "  [FAIL] Avalonia exceeds memory target ($($avaloniaResults.AvgMemory)MB is greater than ${memoryTarget}MB)" -ForegroundColor Red
    }

    if ($tauriResults.AvgStartup -lt $startupTarget) {
        Write-Host "  [PASS] Tauri meets startup target ($($tauriResults.AvgStartup)ms is less than ${startupTarget}ms)" -ForegroundColor Green
    } else {
        Write-Host "  [FAIL] Tauri exceeds startup target ($($tauriResults.AvgStartup)ms is greater than ${startupTarget}ms)" -ForegroundColor Red
    }

    if ($tauriResults.AvgMemory -lt $memoryTarget) {
        Write-Host "  [PASS] Tauri meets memory target ($($tauriResults.AvgMemory)MB is less than ${memoryTarget}MB)" -ForegroundColor Green
    } else {
        Write-Host "  [FAIL] Tauri exceeds memory target ($($tauriResults.AvgMemory)MB is greater than ${memoryTarget}MB)" -ForegroundColor Red
    }

    Write-Host ""

    # Save results to file
    $resultsFile = Join-Path $pocDir "benchmark-results.json"
    $results = @{
        Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        Avalonia = $avaloniaResults
        Tauri = $tauriResults
    }
    $results | ConvertTo-Json -Depth 10 | Out-File $resultsFile
    Write-Host "Results saved to: $resultsFile" -ForegroundColor Cyan
}

Write-Host ""
Write-Host "Benchmark complete!" -ForegroundColor Green

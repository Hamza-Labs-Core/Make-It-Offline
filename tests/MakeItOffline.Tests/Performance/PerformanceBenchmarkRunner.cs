using System;
using System.IO;
using System.Reflection;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Exporters.Csv;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Reports;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Validators;

namespace MakeItOffline.Tests.Performance;

/// <summary>
/// Runner for performance benchmarks
/// Use this to run comprehensive performance tests with BenchmarkDotNet
/// </summary>
public class PerformanceBenchmarkRunner
{
    public static void RunBenchmarks(string[] args)
    {
        // Configure benchmark settings
        var config = ManualConfig
            .Create(DefaultConfig.Instance)
            .AddDiagnoser(MemoryDiagnoser.Default)
            .AddDiagnoser(ThreadingDiagnoser.Default)
            .AddExporter(CsvExporter.Default)
            .AddExporter(HtmlExporter.Default)
            .AddExporter(MarkdownExporter.GitHub)
            .AddLogger(ConsoleLogger.Default)
            .AddValidator(JitOptimizationsValidator.DontFailOnError)
            .WithOptions(ConfigOptions.DisableOptimizationsValidator);

        // Run specific benchmark or all
        if (args.Length > 0)
        {
            switch (args[0].ToLower())
            {
                case "startup":
                    BenchmarkRunner.Run<StartupPerformanceBenchmarks>(config);
                    break;
                case "memory":
                    BenchmarkRunner.Run<MemoryPerformanceBenchmarks>(config);
                    break;
                case "concurrent":
                    Console.WriteLine("Concurrent benchmarks not available - use xunit tests instead");
                    break;
                case "search":
                    BenchmarkRunner.Run<SearchPerformanceBenchmarks>(config);
                    break;
                case "all":
                    RunAllBenchmarks(config);
                    break;
                default:
                    PrintUsage();
                    break;
            }
        }
        else
        {
            PrintUsage();
        }
    }

    private static void RunAllBenchmarks(IConfig config)
    {
        Console.WriteLine("Running all performance benchmarks...");
        Console.WriteLine("This may take a while. Results will be saved to BenchmarkDotNet.Artifacts folder.");
        Console.WriteLine();

        var summary1 = BenchmarkRunner.Run<StartupPerformanceBenchmarks>(config);
        var summary2 = BenchmarkRunner.Run<MemoryPerformanceBenchmarks>(config);
        // SearchPerformanceBenchmarks has Xunit tests, not BenchmarkDotNet benchmarks

        Console.WriteLine("\n=== Performance Benchmark Summary ===\n");
        PrintSummary("Startup Performance", summary1);
        PrintSummary("Memory Performance", summary2);
    }

    private static void PrintSummary(string name, Summary? summary)
    {
        if (summary == null)
        {
            Console.WriteLine($"{name}: Failed to run");
            return;
        }

        Console.WriteLine($"{name}:");
        Console.WriteLine($"  Total benchmarks: {summary.BenchmarksCases.Length}");
        Console.WriteLine($"  Has errors: {summary.HasCriticalValidationErrors}");

        if (summary.BenchmarksCases.Length > 0)
        {
            foreach (var benchmark in summary.BenchmarksCases)
            {
                var report = summary.Reports.FirstOrDefault(r => r.BenchmarkCase == benchmark);
                if (report?.ResultStatistics != null)
                {
                    Console.WriteLine($"  - {benchmark.Descriptor.WorkloadMethodDisplayInfo}: " +
                                    $"{report.ResultStatistics.Mean / 1_000_000:F2} ms");
                }
            }
        }
        Console.WriteLine();
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Make-It-Offline Performance Benchmark Runner");
        Console.WriteLine("=============================================");
        Console.WriteLine();
        Console.WriteLine("Usage: dotnet run --configuration Release -- [benchmark]");
        Console.WriteLine();
        Console.WriteLine("Available benchmarks:");
        Console.WriteLine("  startup   - Run startup performance benchmarks");
        Console.WriteLine("  memory    - Run memory usage benchmarks");
        Console.WriteLine("  concurrent - Run concurrent download benchmarks");
        Console.WriteLine("  search    - Run search performance benchmarks");
        Console.WriteLine("  all       - Run all benchmarks");
        Console.WriteLine();
        Console.WriteLine("Example:");
        Console.WriteLine("  dotnet run --configuration Release -- all");
    }
}

/// <summary>
/// Extension class to run performance tests from unit tests
/// </summary>
public static class PerformanceTestRunner
{
    /// <summary>
    /// Run performance benchmarks and return results
    /// </summary>
    public static BenchmarkReport RunBenchmarks<T>() where T : new()
    {
        var config = ManualConfig
            .Create(DefaultConfig.Instance)
            .AddDiagnoser(MemoryDiagnoser.Default)
            .WithOptions(ConfigOptions.DisableOptimizationsValidator);

        var summary = BenchmarkRunner.Run<T>(config);

        return new BenchmarkReport
        {
            HasErrors = summary.HasCriticalValidationErrors,
            TotalBenchmarks = summary.BenchmarksCases.Length,
            Results = summary.Reports.Select(r => new BenchmarkResult
            {
                Name = r.BenchmarkCase.Descriptor.WorkloadMethodDisplayInfo,
                MeanMs = r.ResultStatistics?.Mean / 1_000_000 ?? 0,
                AllocatedBytes = r.GcStats.GetBytesAllocatedPerOperation(r.BenchmarkCase) ?? 0
            }).ToList()
        };
    }
}

public class BenchmarkReport
{
    public bool HasErrors { get; set; }
    public int TotalBenchmarks { get; set; }
    public List<BenchmarkResult> Results { get; set; } = new();
}

public class BenchmarkResult
{
    public string Name { get; set; } = string.Empty;
    public double MeanMs { get; set; }
    public long AllocatedBytes { get; set; }
}
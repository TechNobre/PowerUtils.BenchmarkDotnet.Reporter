using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Exporters;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Benchmarks;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Models;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Statistics;
using static PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models.ComparerReport;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare;

public sealed class CompareHandler(
    Func<string?, List<BenchmarkReport>> readBenchmarks,
    ICompareValidator validator,
    IServiceProvider provider)
{
    private readonly Func<string?, List<BenchmarkReport>> _readBenchmarks = readBenchmarks;
    private readonly ICompareValidator _validator = validator;
    private readonly IServiceProvider _provider = provider;


    public int Execute(CompareOptions options)
    {
        if(string.IsNullOrWhiteSpace(options.Baseline))
        {
            throw new DomainException("The baseline path is required. Set it via --baseline (-b), the PBREPORTER_COMPARE__BASELINE environment variable, or the config file.");
        }

        if(string.IsNullOrWhiteSpace(options.Target))
        {
            throw new DomainException("The target path is required. Set it via --target (-t), the PBREPORTER_COMPARE__TARGET environment variable, or the config file.");
        }

        var baselineBenchmarks = _readBenchmarks(options.Baseline);
        var targetBenchmarks = _readBenchmarks(options.Target);

        var report = new ComparerReport();
        report.Warnings.AddRange(options.ConfigurationWarnings);

        _compare(report, baselineBenchmarks, targetBenchmarks);

        _validator.EvaluateThresholds(
            report,
            options.MeanThreshold,
            options.AllocationThreshold,
            options.NoiseFloorMean);

        foreach(var format in options.Formats)
        {
            // Generate the final report using the specified exporter
            _provider
                .GetRequiredKeyedService<IExporter>(format.ToLowerInvariant())
                .Generate(report, options.Output);
        }

        return _getExitCode(options, report);
    }


    private void _compare(ComparerReport report, List<BenchmarkReport> baselineBenchmarks, List<BenchmarkReport> targetBenchmarks)
    {
        // A job added or removed on one side has to be named on both
        BenchmarkJobs.IdentifyJobs(baselineBenchmarks, targetBenchmarks);

        var matches = BenchmarkPairing.Pair(baselineBenchmarks, targetBenchmarks);
        for(var i = 0; i < baselineBenchmarks.Count; i++)
        {
            var targetBenchmark = matches[i];
            if(targetBenchmark is not null)
            {
                // This target is matched with a baseline, so remove it from the list.
                //   What is left after this loop has no baseline, and the next loop reports it as new.
                targetBenchmarks.Remove(targetBenchmark);
            }

            _compareBaseline(report, baselineBenchmarks[i], targetBenchmark);
        }

        // Add the unmatched benchmarks from the target report.
        foreach(var targetBenchmark in targetBenchmarks)
        {
            if(targetBenchmark.HasFailed())
            {
                report.Failures.Add(targetBenchmark.ToFailureMessage());
                continue;
            }

            report.Add(_buildComparison(null, targetBenchmark));
        }
    }


    private void _compareBaseline(ComparerReport report, BenchmarkReport baselineBenchmark, BenchmarkReport? targetBenchmark)
    {
        if(targetBenchmark?.HasFailed() == true)
        {
            report.Failures.Add(targetBenchmark.ToFailureMessage());
            return;
        }

        if(baselineBenchmark.HasFailed())
        {
            // The new code isn't at fault, but there is nothing to compare it with.
            report.Warnings.Add(baselineBenchmark.ToFailureMessage("Baseline benchmark"));

            if(targetBenchmark is not null)
            {
                report.Add(_buildComparison(null, targetBenchmark));
            }

            return;
        }

        // A renamed or deleted benchmark would otherwise drop out of every check unnoticed
        if(targetBenchmark is null)
        {
            report.Warnings.Add($"Benchmark '{baselineBenchmark.DisplayName()}' is in the baseline but not in the target.");
        }

        var validationMessages = _validator.ValidateHostEnvironment(baselineBenchmark, targetBenchmark);
        if(validationMessages?.Count > 0)
        {
            report.Warnings.AddRange(validationMessages);
        }

        report.Add(_buildComparison(baselineBenchmark, targetBenchmark));
    }


    private static int _getExitCode(CompareOptions options, ComparerReport report)
    {
        // A benchmark that didn't run was never compared, so it takes precedence and needs no opt-in flag.
        if(report.Failures.Count > 0)
        {
            return Constants.ExitCodes.ERROR;
        }

        // Who sets a threshold expects it to fail the run, and a warning must not hide it
        if(report.HitThresholds.Count > 0)
        {
            return Constants.ExitCodes.THRESHOLD_HIT;
        }

        if(options.FailOnWarnings && report.Warnings.Count > 0)
        {
            return Constants.ExitCodes.WARNING;
        }

        return Constants.ExitCodes.SUCCESS;
    }


    private static Comparison _buildComparison(BenchmarkReport? baselineBenchmark, BenchmarkReport? targetBenchmark)
        => new()
        {
            Type = baselineBenchmark?.Type ?? targetBenchmark?.Type,
            Name = baselineBenchmark?.Method ?? targetBenchmark?.Method,
            FullName = baselineBenchmark?.FullName ?? targetBenchmark?.FullName,
            Job = targetBenchmark?.Job ?? baselineBenchmark?.Job,

            Mean = MetricComparison.CalculateExecutionTime(
                baselineBenchmark?.Statistics?.Mean,
                targetBenchmark?.Statistics?.Mean,
                MannWhitney.PValue(
                    baselineBenchmark?.Statistics?.OriginalValues,
                    targetBenchmark?.Statistics?.OriginalValues),
                baselineBenchmark?.Statistics?.ConfidenceInterval?.Margin,
                targetBenchmark?.Statistics?.ConfidenceInterval?.Margin),

            Gen0Collections = MetricComparison.CalculateGarbageCollectionOperations(
                baselineBenchmark?.Memory?.Gen0Collections,
                baselineBenchmark?.Memory?.TotalOperations,
                targetBenchmark?.Memory?.Gen0Collections,
                targetBenchmark?.Memory?.TotalOperations),

            Gen1Collections = MetricComparison.CalculateGarbageCollectionOperations(
                baselineBenchmark?.Memory?.Gen1Collections,
                baselineBenchmark?.Memory?.TotalOperations,
                targetBenchmark?.Memory?.Gen1Collections,
                targetBenchmark?.Memory?.TotalOperations),

            Gen2Collections = MetricComparison.CalculateGarbageCollectionOperations(
                baselineBenchmark?.Memory?.Gen2Collections,
                baselineBenchmark?.Memory?.TotalOperations,
                targetBenchmark?.Memory?.Gen2Collections,
                targetBenchmark?.Memory?.TotalOperations),

            Allocated = MetricComparison.CalculateMemoryUsage(
                baselineBenchmark?.Memory?.BytesAllocatedPerOperation,
                targetBenchmark?.Memory?.BytesAllocatedPerOperation)
        };
}

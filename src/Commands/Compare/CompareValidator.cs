using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Benchmarks;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Models;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Statistics;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Thresholds;
using static PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models.ComparerReport;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare;

public interface ICompareValidator
{
    List<string> ValidateHostEnvironment(BenchmarkReport? baseline, BenchmarkReport? target);
    void EvaluateThresholds(ComparerReport report, IReadOnlyList<KeyValuePair<string, string>> meanThresholds, IReadOnlyList<KeyValuePair<string, string>> allocationThresholds, decimal noiseFloorMean = 0);
}

public sealed class CompareValidator : ICompareValidator
{
    private static readonly (string Label, Func<BenchmarkHeader.HostEnvironmentInfoRecord?, object?> Select)[] _hostEnvironmentChecks =
    [
        ("BenchmarkDotNet Version", info => info?.BenchmarkDotNetVersion),
        ("OS Version", info => info?.OsVersion),
        ("Processor Name", info => info?.ProcessorName),
        ("Physical Processor Count", info => info?.PhysicalProcessorCount),
        ("Physical Core Count", info => info?.PhysicalCoreCount),
        ("Logical Core Count", info => info?.LogicalCoreCount),
        ("Runtime Version", info => info?.RuntimeVersion),
        ("Architecture", info => info?.Architecture),
        ("DotNet CLI Version", info => info?.DotNetCliVersion),
        ("Chronometer Frequency", info => info?.ChronometerFrequency?.Hertz)
    ];


    public List<string> ValidateHostEnvironment(BenchmarkReport? baseline, BenchmarkReport? target)
    {
        var messages = new List<string>();

        if(baseline is null)
        {
            return messages;
        }

        if(target is null)
        {
            return messages;
        }

        var baselineInfo = baseline.Header?.HostEnvironmentInfo;
        var targetInfo = target.Header?.HostEnvironmentInfo;

        foreach(var (label, select) in _hostEnvironmentChecks)
        {
            var baselineValue = select(baselineInfo);
            var targetValue = select(targetInfo);

            if(!_valuesEquivalent(baselineValue, targetValue))
            {
                messages.Add($"[{baseline.DisplayName()}] {label} is different: '{baselineValue}' != '{targetValue}'");
            }
        }

        messages.AddIfNotRelease(baseline, "baseline");
        messages.AddIfNotRelease(target, "target");
        messages.AddIfDebuggerAttached(baseline, "baseline");
        messages.AddIfDebuggerAttached(target, "target");

        return messages;


        static bool _valuesEquivalent(object? left, object? right)
            => left is string || right is string
                ? ((string?)left).EquivalentTo((string?)right)
                : Equals(left, right);
    }


    public void EvaluateThresholds(ComparerReport report, IReadOnlyList<KeyValuePair<string, string>> meanThresholds, IReadOnlyList<KeyValuePair<string, string>> allocationThresholds, decimal noiseFloorMean = 0)
    {
        _evaluate(report, meanThresholds, "Mean", c => c.Mean, growthFromZeroHits: false, noiseFloorMean, value =>
        {
            var threshold = TimeThreshold.Parse(value);
            return (threshold.Value, threshold.IsPercentage);
        });

        // Unlike a mean of 0, which is measurement noise, 0 B is exact: losing it is always a regression
        _evaluate(report, allocationThresholds, "Allocation", c => c.Allocated, growthFromZeroHits: true, noiseFloorMean, value =>
        {
            var threshold = MemoryThreshold.Parse(value);
            return (threshold.Value, threshold.IsPercentage);
        });


        static void _evaluate(
            ComparerReport report,
            IReadOnlyList<KeyValuePair<string, string>> rules,
            string label,
            Func<Comparison, MetricComparison?> metricSelector,
            bool growthFromZeroHits,
            decimal noiseFloorMean,
            Func<string, (decimal Value, bool IsPercentage)> parse)
        {
            if(rules.Count == 0)
            {
                return;
            }

            var resolved = ThresholdResolver.Resolve(rules, parse);
            report.Warnings.AddRange(ThresholdResolver.FindUnmatchedRules(resolved, report.Comparisons.Select(c => c.FullName).ToList(), label));

            foreach(var comparison in report.Comparisons)
            {
                var best = ThresholdResolver.FindMatch(resolved, comparison.FullName);

                if(best is null)
                {
                    continue;
                }

                // A new benchmark has nothing to be compared with, and a removed one is already warned about
                if(comparison.Mean?.Status is ComparisonStatus.New or ComparisonStatus.Removed)
                {
                    continue;
                }

                var metric = metricSelector(comparison);

                if(metric?.Diff is null)
                {
                    report.Warnings.Add(ThresholdResolver.NotCheckedMessage(label, BenchmarkJobs.DisplayName(comparison.FullName, comparison.Job)));
                    continue;
                }

                if(_isExceeded(metric, best.Value, growthFromZeroHits) && _isAboveNoise(report, metric, comparison, noiseFloorMean))
                {
                    report.HitThresholds.Add(_hitMessage(label, comparison, best.Value.Pattern));
                }
            }
        }
    }


    // A percentage threshold is checked against the percentage difference, any other against the absolute one
    private static bool _isExceeded(MetricComparison metric, ThresholdResolver.ResolvedThreshold threshold, bool growthFromZeroHits)
    {
        if(!threshold.IsPercentage)
        {
            return metric.Diff > threshold.Value;
        }

        // There is no percentage when the baseline is 0, and any growth is above every percentage
        return metric.DiffPercentage > threshold.Value
            || (growthFromZeroHits && metric is { Baseline: 0, Diff: > 0 });
    }


    private static string _hitMessage(string label, Comparison comparison, string pattern)
    {
        // The '*' pattern is the implicit catch-all (a bare, unscoped threshold value), so it's omitted from the message
        var ruleSuffix = pattern == NamespacesUtils.WILDCARD.ToString()
            ? ""
            : $" (rule: {pattern})";

        return $"{label} threshold hit for '{BenchmarkJobs.DisplayName(comparison.FullName, comparison.Job)}'{ruleSuffix}";
    }


    // Only the time is noisy: allocations are exact
    private static bool _isAboveNoise(ComparerReport report, MetricComparison metric, Comparison comparison, decimal noiseFloorMean)
    {
        if(metric.Unit != MetricComparison.DEFAULT_UNIT_EXECUTION_TIME)
        {
            return true;
        }

        var name = BenchmarkJobs.DisplayName(comparison.FullName, comparison.Job);

        // Too small to mean anything, however stable the measurements are
        if(metric.Diff < noiseFloorMean)
        {
            report.Warnings.Add($"Mean threshold not applied to '{name}': the difference ({metric.Diff.BeautifyTime()}) is below the noise floor ({noiseFloorMean.BeautifyTime()}).");
            return false;
        }

        // Without enough measurements the threshold still counts, otherwise real regressions would pass
        if(metric.PValue is null)
        {
            report.Warnings.Add($"Noise of '{name}' wasn't checked: there are too few measurements.");
            return true;
        }

        if(metric.PValue < MannWhitney.SIGNIFICANCE_LEVEL)
        {
            return true;
        }

        report.Warnings.Add(string.Create(CultureInfo.InvariantCulture,
            $"Mean threshold not applied to '{name}': the difference is not significant (p = {metric.PValue:0.###})."));
        return false;
    }
}

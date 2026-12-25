using System.Collections.Generic;
using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting;
using static PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models.ComparerReport;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Exporters;

internal readonly record struct GenPresence(bool Gen0, bool Gen1, bool Gen2, bool Job, bool Error = false);

internal static class ComparisonTableBuilder
{
    public static GenPresence DetectGenPresence(ComparerReport report)
        => new(
            report.Comparisons.Any(c => c.Gen0Collections is not null),
            report.Comparisons.Any(c => c.Gen1Collections is not null),
            report.Comparisons.Any(c => c.Gen2Collections is not null),
            report.Comparisons.Any(c => c.Job is not null),
            report.Comparisons.Any(c => c.Mean?.BaselineError is not null || c.Mean?.TargetError is not null));

    public static List<string> BuildHeader(GenPresence gens)
    {
        var header = new List<string> { "Report", "Type", "Method" };

        if(gens.Job)
        {
            header.Add("Job");
        }

        header.Add("Mean");

        if(gens.Error)
        {
            header.Add("Error");
        }

        if(gens.Gen0)
        {
            header.Add("Gen0");
        }
        if(gens.Gen1)
        {
            header.Add("Gen1");
        }
        if(gens.Gen2)
        {
            header.Add("Gen2");
        }

        header.Add("Allocated");

        return header;
    }

    public static List<string?> BuildBaselineRow(Comparison comparison, GenPresence gens)
    {
        var row = new List<string?>
        {
            "Baseline",
            comparison.Type,
            comparison.Name
        };

        if(gens.Job)
        {
            row.Add(comparison.Job);
        }

        row.Add(comparison.Mean?.Baseline.BeautifyTime());

        if(gens.Error)
        {
            row.Add(comparison.Mean?.BaselineError.BeautifyTime());
        }

        if(gens.Gen0)
        {
            row.Add(comparison.Gen0Collections?.Baseline.BeautifyCollections());
        }
        if(gens.Gen1)
        {
            row.Add(comparison.Gen1Collections?.Baseline.BeautifyCollections());
        }
        if(gens.Gen2)
        {
            row.Add(comparison.Gen2Collections?.Baseline.BeautifyCollections());
        }

        row.Add(comparison.Allocated?.Baseline.BeautifyMemory());

        return row;
    }

    public static List<string?> BuildTargetRow(Comparison comparison, GenPresence gens)
    {
        var status = comparison.Mean?.Status is ComparisonStatus.Removed or ComparisonStatus.New
            ? $"[{comparison.Mean?.Status.ToString().ToUpper()}]"
            : null;

        var row = new List<string?>
        {
            "Target",
            null,
            status
        };

        if(gens.Job)
        {
            row.Add(null);
        }

        row.Add(_withDiff(comparison.Mean?.Target.BeautifyTime(), comparison.Mean));

        if(gens.Error)
        {
            row.Add(comparison.Mean?.TargetError.BeautifyTime());
        }

        if(gens.Gen0)
        {
            row.Add(_withDiff(comparison.Gen0Collections?.Target.BeautifyCollections(), comparison.Gen0Collections));
        }
        if(gens.Gen1)
        {
            row.Add(_withDiff(comparison.Gen1Collections?.Target.BeautifyCollections(), comparison.Gen1Collections));
        }
        if(gens.Gen2)
        {
            row.Add(_withDiff(comparison.Gen2Collections?.Target.BeautifyCollections(), comparison.Gen2Collections));
        }

        row.Add(_withDiff(comparison.Allocated?.Target.BeautifyMemory(), comparison.Allocated));

        return row;
    }


    private static string? _withDiff(string? value, MetricComparison? metric)
        // A change from 0 has no percentage to show
        => metric?.Status is ComparisonStatus.Better or ComparisonStatus.Worse && metric.DiffPercentage is not null
            ? $"{value} ({metric.DiffPercentage.BeautifyPercentage()})"
            : value;
}

using System.IO;
using System.Linq;
using System.Text;
using MarkdownLog;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Gate.Models;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting;
using static PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting.IOUtils;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Gate.Exporters;

public sealed class MarkdownExporter(FileWriter writer) : IExporter
{
    private const int RIGHT_ALIGNED_FROM_COLUMN = 2; // "Mean" onward is right-aligned; "Type"/"Method" stay left-aligned

    private readonly FileWriter _writer = writer;

    public void Generate(GateReport report, string outputDirectory)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# BENCHMARK GATE REPORT");
        sb.AppendLine();

        if(report.Failures.Count != 0)
        {
            sb.AppendLine("## ❌ FAILURES:");
            sb.AppendLine();

            foreach(var failure in report.Failures)
            {
                sb.AppendLine($"    * {failure}");
            }

            sb.AppendLine();
            sb.AppendLine();
        }

        if(report.Warnings.Count != 0)
        {
            sb.AppendLine("## ⚠️ WARNINGS:");
            sb.AppendLine();
        }

        foreach(var warning in report.Warnings)
        {
            sb.AppendLine($"    * {warning}");
        }

        if(report.Warnings.Count != 0)
        {
            sb.AppendLine();
            sb.AppendLine();
        }

        sb.AppendLine("## 📊 RESULTS:");
        sb.AppendLine();

        if(report.Results.Count == 0)
        {
            sb.Append("    NO BENCHMARKS FOUND.");
        }
        else
        {
            sb.Append(_buildTable(report));
        }


        if(report.HitThresholds.Count != 0)
        {
            sb.AppendLine();
            sb.AppendLine();
            sb.AppendLine("## 🚨 THRESHOLD VIOLATIONS:");
            sb.AppendLine();
            foreach(var hitThreshold in report.HitThresholds.Order())
            {
                sb.AppendLine($"    * {hitThreshold};");
            }
        }

        _writer(
            Path.Combine(outputDirectory, "benchmark-gate-report.md"),
            sb.ToString());
    }

    private static string _buildTable(GateReport report)
    {
        var hasJobs = GateTableBuilder.HasJobs(report);
        var rightAlignedFrom = hasJobs ? RIGHT_ALIGNED_FROM_COLUMN + 1 : RIGHT_ALIGNED_FROM_COLUMN;

        var hasErrors = GateTableBuilder.HasErrors(report);
        var columns = GateTableBuilder.BuildHeader(hasJobs, hasErrors)
            .Select((text, index) => new TableColumn
            {
                HeaderCell = new TableCell { Text = text },
                Alignment = index >= rightAlignedFrom
                    ? TableColumnAlignment.Right
                    : default
            })
            .ToList();

        var rows = report.Results
            .Select(result => GateTableBuilder.BuildRow(result, hasJobs, hasErrors).ToTableRow())
            .ToList();

        var table = new Table
        {
            Columns = columns,
            Rows = rows
        };

        return table.ToMarkdown();
    }
}

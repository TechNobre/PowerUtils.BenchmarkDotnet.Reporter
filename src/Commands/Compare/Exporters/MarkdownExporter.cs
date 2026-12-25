using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MarkdownLog;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting;
using static PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting.IOUtils;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Exporters;

public sealed class MarkdownExporter(FileWriter writer) : IExporter
{
    private const int RIGHT_ALIGNED_FROM_COLUMN = 3; // "Mean" onward is right-aligned; "Report"/"Type"/"Method" stay left-aligned

    private readonly FileWriter _writer = writer;

    public void Generate(ComparerReport report, string outputDirectory)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# BENCHMARK COMPARISON REPORT");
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

        if(report.Comparisons.Count == 0)
        {
            sb.Append("    NO COMPARISONS FOUND.");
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
            Path.Combine(outputDirectory, "benchmark-comparison-report.md"),
            sb.ToString());
    }

    private static string _buildTable(ComparerReport report)
    {
        var gens = ComparisonTableBuilder.DetectGenPresence(report);

        var rightAlignedFrom = gens.Job ? RIGHT_ALIGNED_FROM_COLUMN + 1 : RIGHT_ALIGNED_FROM_COLUMN;

        var columns = ComparisonTableBuilder.BuildHeader(gens)
            .Select((text, index) => new TableColumn
            {
                HeaderCell = new TableCell { Text = text },
                Alignment = index >= rightAlignedFrom
                    ? TableColumnAlignment.Right
                    : default
            })
            .ToList();

        var rows = new List<TableRow>();
        foreach(var comparison in report.Comparisons)
        {
            rows.Add(ComparisonTableBuilder.BuildBaselineRow(comparison, gens).ToTableRow());
            rows.Add(ComparisonTableBuilder.BuildTargetRow(comparison, gens).ToTableRow());
        }

        var table = new Table
        {
            Columns = columns,
            Rows = rows
        };

        return table.ToMarkdown();
    }
}

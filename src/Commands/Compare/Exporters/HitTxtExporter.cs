using System.IO;
using System.Text;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models;
using static PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting.IOUtils;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Exporters;

public sealed class HitTxtExporter(FileWriter writer) : IExporter
{
    private readonly FileWriter _writer = writer;

    public void Generate(ComparerReport report, string outputDirectory)
    {
        var sb = new StringBuilder();

        foreach(var failure in report.Failures)
        {
            sb.AppendLine(failure);
        }

        foreach(var warning in report.Warnings)
        {
            sb.AppendLine(warning);
        }

        foreach(var hit in report.HitThresholds)
        {
            sb.AppendLine(hit);
        }

        if(sb.Length > 0)
        {
            _writer(
                Path.Combine(outputDirectory, "benchmark-comparison-hits.txt"),
                sb.ToString());
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Gate.Models;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Gate.Exporters;

internal static class GateTableBuilder
{
    public static bool HasJobs(GateReport report)
        => report.Results.Any(r => r.Job is not null);

    public static List<string> BuildHeader(bool hasJobs)
        => hasJobs
            ? ["Type", "Method", "Job", "Mean", "Allocated"]
            : ["Type", "Method", "Mean", "Allocated"];

    public static List<string?> BuildRow(GateReport.Result result, bool hasJobs)
    {
        var row = new List<string?> { result.Type, result.Name };

        if(hasJobs)
        {
            row.Add(result.Job);
        }

        row.Add(result.Mean.BeautifyTime());
        row.Add(result.Allocated.BeautifyMemory());

        return row;
    }
}

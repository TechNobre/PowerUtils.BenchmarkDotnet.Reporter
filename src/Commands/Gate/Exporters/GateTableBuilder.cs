using System.Collections.Generic;
using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Gate.Models;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Gate.Exporters;

internal static class GateTableBuilder
{
    public static bool HasJobs(GateReport report)
        => report.Results.Any(r => r.Job is not null);

    public static bool HasErrors(GateReport report)
        => report.Results.Any(r => r.MeanError is not null);

    public static List<string> BuildHeader(bool hasJobs, bool hasErrors = false)
    {
        var header = new List<string> { "Type", "Method" };

        if(hasJobs)
        {
            header.Add("Job");
        }

        header.Add("Mean");

        if(hasErrors)
        {
            header.Add("Error");
        }

        header.Add("Allocated");

        return header;
    }

    public static List<string?> BuildRow(GateReport.Result result, bool hasJobs, bool hasErrors = false)
    {
        var row = new List<string?> { result.Type, result.Name };

        if(hasJobs)
        {
            row.Add(result.Job);
        }

        row.Add(result.Mean.BeautifyTime());

        if(hasErrors)
        {
            row.Add(result.MeanError.BeautifyTime());
        }

        row.Add(result.Allocated.BeautifyMemory());

        return row;
    }
}

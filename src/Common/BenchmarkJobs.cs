using System;
using System.Collections.Generic;
using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Models;

namespace PowerUtils.BenchmarkDotnet.Reporter.Common;

/// <summary>
/// The same benchmark can run in several jobs or runtimes. They share the FullName and differ in the DisplayInfo,
/// for example "Type.Method: Job-ABC(Runtime=.NET 8.0) [Size=1]".
/// </summary>
public static class BenchmarkJobs
{
    /// <summary>
    /// The name used in messages: the job is only part of it when it's needed to tell results apart.
    /// </summary>
    public static string? DisplayName(string? fullName, string? job)
        => job is null ? fullName : $"{fullName} [{job}]";

    public static string? DisplayName(this BenchmarkReport benchmark)
        => DisplayName(benchmark.FullName, benchmark.Job);

    /// <summary>
    /// Sets <see cref="BenchmarkReport.Job"/> on the benchmarks whose name is repeated in one of the lists.
    /// </summary>
    public static void IdentifyJobs(params IReadOnlyList<BenchmarkReport>[] reports)
    {
        var repeated = reports
            .SelectMany(report => report.GroupBy(b => b.FullName, StringComparer.Ordinal))
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.Ordinal);

        foreach(var benchmark in reports.SelectMany(report => report))
        {
            if(repeated.Contains(benchmark.FullName))
            {
                benchmark.Job = _jobName(benchmark);
            }
        }
    }

    private static string? _jobName(BenchmarkReport benchmark)
    {
        var name = benchmark.DisplayInfo;
        if(name is null)
        {
            return null;
        }

        // Drop the parameters, then the job characteristics, and keep what follows the benchmark name
        if(!string.IsNullOrEmpty(benchmark.Parameters) && name.LastIndexOf(" [", StringComparison.Ordinal) is var parameters and >= 0)
        {
            name = name[..parameters];
        }

        var start = name.LastIndexOf(": ", StringComparison.Ordinal);
        name = start < 0 ? name : name[(start + 2)..];

        var characteristics = name.IndexOf('(');
        return characteristics < 0 ? name : name[..characteristics];
    }
}

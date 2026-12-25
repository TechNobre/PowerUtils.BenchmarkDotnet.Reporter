using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Models;

namespace PowerUtils.BenchmarkDotnet.Reporter.Common.Benchmarks;

public static class BenchmarkReportLoader
{
    public const string REPORT_FILE_ENDS = ".json";


    public static List<BenchmarkReport> ReadBenchmarkReports(string? path)
    {
        var benchmarks = new List<BenchmarkReport>();
        var seen = new Dictionary<(string?, string?), BenchmarkReport>();

        foreach(var benchmark in ReadJsonBenchmarkReports(path).SelectMany(s => s.Benchmarks ?? []))
        {
            if(seen.TryAdd((benchmark.FullName, benchmark.DisplayInfo), benchmark))
            {
                benchmarks.Add(benchmark);
                continue;
            }

            // Each JSON exporter writes its own copy. Different results are different runs, and picking one would be a guess.
            var first = seen[(benchmark.FullName, benchmark.DisplayInfo)];
            if(!_hasSameResults(first, benchmark))
            {
                // Within one file it isn't two runs: BenchmarkDotNet wrote two benchmarks that look the same
                throw new DomainException(first.Header?.FilePath == benchmark.Header?.FilePath
                    ? $"Benchmark '{benchmark.FullName}' has different results that can't be told apart in '{benchmark.Header?.FilePath}'. If parameter values have the same text, make it distinct by overriding ToString()."
                    : $"Benchmark '{benchmark.FullName}' has different results for the same job in '{first.Header?.FilePath}' and '{benchmark.Header?.FilePath}'. Keep only one run of it.");
            }
        }

        // With nothing to check, a successful run would only hide a wrong path or a run that produced no results
        if(benchmarks.Count == 0)
        {
            throw new DomainException($"No benchmarks found in '{path}'.");
        }

        BenchmarkJobs.IdentifyJobs(benchmarks);

        return benchmarks;
    }

    // Only what is checked or shown: the brief formats don't have the measurements
    private static bool _hasSameResults(BenchmarkReport first, BenchmarkReport second)
        => first.Statistics?.Mean == second.Statistics?.Mean
            && first.Memory?.BytesAllocatedPerOperation == second.Memory?.BytesAllocatedPerOperation
            && first.Memory?.Gen0Collections == second.Memory?.Gen0Collections
            && first.Memory?.Gen1Collections == second.Memory?.Gen1Collections
            && first.Memory?.Gen2Collections == second.Memory?.Gen2Collections
            && first.Memory?.TotalOperations == second.Memory?.TotalOperations;

    public static JsonBenchmarkReports[] ReadJsonBenchmarkReports(string? path)
    {
        var paths = GetJsonReport(path);

        var reports = new JsonBenchmarkReports[paths.Length];
        for(var i = 0; i < paths.Length; i++)
        {
            var content = File.ReadAllText(paths[i]);

            try
            {
                reports[i] = JsonSerializer.Deserialize<JsonBenchmarkReports>(content)
                    ?? throw new DomainException($"Failed to deserialize the {paths[i]} file");
            }
            catch(JsonException jsonException)
            {
                throw new DomainException(
                    $"Failed to deserialize the file '{paths[i]}'. {jsonException.Message}",
                    jsonException);
            }

            reports[i].FilePath = Path.GetFullPath(paths[i]);
            reports[i].FileName = Path.GetFileName(paths[i]);

            foreach(var benchmark in reports[i].Benchmarks ?? [])
            {
                benchmark.Header = new BenchmarkHeader
                {
                    FilePath = reports[i].FilePath,
                    FileName = reports[i].FileName,
                    Title = reports[i].Title,
                    HostEnvironmentInfo = reports[i].HostEnvironmentInfo
                };
            }
        }

        return reports;
    }

    public static string[] GetJsonReport(string? path)
    {
        if(string.IsNullOrWhiteSpace(path))
        {
            throw new DomainException("The provided path is null or empty");
        }

        if(Directory.Exists(path))
        {
            var files = Directory.GetFiles(
                path,
                $"*{REPORT_FILE_ENDS}",
                SearchOption.AllDirectories);

            if(files.Length == 0)
            {
                throw new DomainException($"No {REPORT_FILE_ENDS} files found in the provided directory '{path}'");
            }

            return files;
        }

        if(File.Exists(path) && Path.GetExtension(path).Equals(REPORT_FILE_ENDS, StringComparison.OrdinalIgnoreCase))
        {
            return [path];
        }

        throw new DomainException($"The provided path '{path}' doesn't exist or is not a {REPORT_FILE_ENDS} file");
    }
}

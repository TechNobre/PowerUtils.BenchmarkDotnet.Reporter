using PowerUtils.BenchmarkDotnet.Reporter.Common.Models;

namespace PowerUtils.BenchmarkDotnet.Reporter.Common.Benchmarks;

public static class BenchmarkFailures
{
    /// <summary>
    /// BenchmarkDotNet writes no statistics for a benchmark that it couldn't measure, for example when it throws.
    /// </summary>
    public static bool HasFailed(this BenchmarkReport benchmark) => benchmark.Statistics is null;

    public static string ToFailureMessage(this BenchmarkReport benchmark, string label = "Benchmark")
        => $"{label} '{benchmark.DisplayName()}' has no results. It failed to run.";
}

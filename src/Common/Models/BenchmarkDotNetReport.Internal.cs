using System.Text.Json.Serialization;

using PowerUtils.BenchmarkDotnet.Reporter.Common.Benchmarks;

namespace PowerUtils.BenchmarkDotnet.Reporter.Common.Models;

// What pbreporter adds to the models of BenchmarkDotNetReport.cs. None of it comes from the BenchmarkDotNet JSON.

public partial class BenchmarkHeader
{
    /// <summary>Full path of the report file, set by <see cref="BenchmarkReportLoader"/>.</summary>
    public string? FilePath { get; set; }

    /// <summary>Name of the report file, set by <see cref="BenchmarkReportLoader"/>.</summary>
    public string? FileName { get; set; }
}

public sealed partial class BenchmarkReport
{
    /// <summary>
    /// The data of the report file this benchmark came from, set by <see cref="BenchmarkReportLoader"/>,
    /// so it isn't lost when the benchmarks of several files are put together.
    /// </summary>
    public BenchmarkHeader? Header { get; set; }

    /// <summary>
    /// The job, set by <see cref="BenchmarkJobs.IdentifyJobs"/> only when the same benchmark has results
    /// for several jobs. Ignored by the serializer so that the input JSON can't fill it.
    /// </summary>
    [JsonIgnore]
    public string? Job { get; set; }
}

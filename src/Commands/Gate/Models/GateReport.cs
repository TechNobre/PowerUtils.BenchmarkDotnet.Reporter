using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Gate.Models;

public sealed class GateReport
{
    public List<string> Failures { get; init; } = [];
    public List<string> Warnings { get; init; } = [];
    public List<Result> Results { get; init; } = [];
    public List<string> HitThresholds { get; init; } = [];


    public sealed class Result
    {
        public required string? Type { get; init; }
        public required string? Name { get; init; }
        public required string? FullName { get; init; }

        /// <summary>Only set when the benchmark has results for several jobs.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Job { get; init; }

        public decimal? Mean { get; init; }

        /// <summary>The Error column of BenchmarkDotNet.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public decimal? MeanError { get; init; }

        public decimal? Allocated { get; init; }
    }
}

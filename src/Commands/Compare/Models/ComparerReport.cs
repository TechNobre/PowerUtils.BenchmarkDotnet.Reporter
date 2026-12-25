using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models;

public sealed class ComparerReport
{
    public List<string> Failures { get; init; } = [];
    public List<string> Warnings { get; init; } = [];
    public List<Comparison> Comparisons { get; private set; } = [];
    public List<string> HitThresholds { get; init; } = [];

    public void Add(Comparison comparison)
    {
        if(comparison.Mean is null && comparison.Allocated is null)
        {
            return;
        }

        Comparisons.Add(comparison);
    }


    public sealed class Comparison
    {
        public required string? Type { get; init; }
        public required string? Name { get; init; }
        public required string? FullName { get; init; }

        /// <summary>Only set when the benchmark has results for several jobs.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Job { get; init; }


        public MetricComparison? Mean { get; set; }

        public MetricComparison? Gen0Collections { get; set; }
        public MetricComparison? Gen1Collections { get; set; }
        public MetricComparison? Gen2Collections { get; set; }

        public MetricComparison? Allocated { get; set; }
    }
}

using System.Collections.Generic;
using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Models;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Commands.Compare;

public sealed class BenchmarkPairingTests
{
    // How to read each case: (baseline, target, expected)
    //   "M:A"     = benchmark M that ran in job A (FullName = M, DisplayInfo = A)
    //   "M:A M:B" = two results, separated by a space
    //   expected  = the target paired with each baseline result, in the baseline order; "-" = no pair
    [Theory]
    // One result on each side: paired even though the job changed
    [InlineData("M:A", "M:B", "M:B")]
    // Same jobs in another order: A goes with A and B with B
    [InlineData("M:A M:B", "M:B M:A", "M:A M:B")]
    // Job B was replaced by job C: B has no pair
    [InlineData("M:A M:B", "M:A M:C", "M:A -")]
    // A job was added in the target: only the same job is paired
    [InlineData("M:A", "M:B M:A", "M:A")]
    // Several jobs in the target and none is the baseline one: no pair
    [InlineData("M:A", "M:B M:C", "-")]
    // Job B was removed from the target: B has no pair
    [InlineData("M:B M:A", "M:A", "- M:A")]
    // The exact name wins over a name that differs only in case
    [InlineData("m:A M:A", "M:A", "- M:A")]
    // Without an exact name, a difference in case is accepted
    [InlineData("m:A", "M:A", "M:A")]
    // Different benchmarks are never paired
    [InlineData("M:A", "X:A", "-")]
    public void Pair_Should_Return_The_Target_Of_Each_Baseline_Benchmark(string baseline, string target, string expected)
    {
        // Act
        var act = BenchmarkPairing.Pair(_parse(baseline), _parse(target));


        // Assert
        string.Join(' ', act.Select(t => t is null ? "-" : $"{t.FullName}:{t.DisplayInfo}"))
            .Should().Be(expected);
    }


    private static List<BenchmarkReport> _parse(string benchmarks)
        => benchmarks
            .Split(' ')
            .Select(b => b.Split(':'))
            .Select(b => new BenchmarkReport { FullName = b[0], DisplayInfo = b[1] })
            .ToList();
}

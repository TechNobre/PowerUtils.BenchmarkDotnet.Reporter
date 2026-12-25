using System.Threading.Tasks;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Helpers;

namespace PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Commands;

/// <summary>
/// A mean above the threshold isn't a regression when the measurements can't tell both runs apart.
/// report-39 and report-40 have a noisy benchmark, 'Noisy', and one with only 3 measurements, 'FewRuns'.
/// </summary>
public sealed class NoiseTests
{
    private static readonly string _baseline = TestDataPath.Resolve("report-39");
    private static readonly string _target = TestDataPath.Resolve("report-40");

    [Fact]
    public async Task When_The_Difference_Is_Only_Noise_Should_Warn_Instead_Of_Hitting_The_Threshold()
    {
        // Arrange & Act
        var result = await ProcessRunner.RunAsync("compare", "-b", _baseline, "-t", _target, "-tm", "5%", "-ft");


        // Assert
        result.StandardOutput.Should()
            .Contain("Mean threshold not applied to 'Demo.Benchmarks.NoisyBenchmarks.Noisy': the difference is not significant (p = 0.841).")
            .And.NotContain("Mean threshold hit for 'Demo.Benchmarks.NoisyBenchmarks.Noisy'");
    }

    [Theory]
    [InlineData(false, Constants.ExitCodes.SUCCESS)]
    [InlineData(true, Constants.ExitCodes.WARNING)]
    public async Task When_The_Only_Checked_Benchmark_Is_Noisy_Should_Not_Exit_With_Threshold_Hit(bool failOnWarnings, int expected)
    {
        // Arrange
        string[] args = ["compare", "-b", _baseline, "-t", _target, "-tm", "Demo.Benchmarks.NoisyBenchmarks.Noisy=5%", "-ft"];


        // Act
        var result = await ProcessRunner.RunAsync(failOnWarnings ? [.. args, "-fw"] : args);


        // Assert
        result.ExitCode.Should().Be(expected);
    }

    [Fact]
    public async Task When_There_Are_Too_Few_Measurements_Should_Hit_The_Threshold_And_Warn()
    {
        // Arrange & Act
        var result = await ProcessRunner.RunAsync("compare", "-b", _baseline, "-t", _target, "-tm", "5%", "-ft");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
        result.StandardOutput.Should()
            .Contain("Mean threshold hit for 'Demo.Benchmarks.NoisyBenchmarks.FewRuns'")
            .And.Contain("Noise of 'Demo.Benchmarks.NoisyBenchmarks.FewRuns' wasn't checked: there are too few measurements.");
    }
}

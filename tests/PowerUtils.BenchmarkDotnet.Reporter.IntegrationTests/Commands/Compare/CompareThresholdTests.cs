using System.Threading.Tasks;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Helpers;

namespace PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Commands.Compare;

public sealed class CompareThresholdTests
{
    [Fact]
    public async Task When_Mean_Threshold_Is_Hit_And_FailOnThresholdHit_Is_Set_Should_Exit_With_ThresholdHit_Code()
    {
        // Arrange
        var baseline = TestDataPath.Resolve("report-01/Benchmark-report-full.json");
        var target = TestDataPath.Resolve("report-04/Benchmark-report-full.json");


        // Act
        var result = await ProcessRunner.RunAsync(
            "compare", "-b", baseline, "-t", target, "-tm", "5%", "-ft");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
        result.StandardOutput.Should().Contain("THRESHOLD VIOLATIONS");
        result.StandardOutput.Should().Contain("Mean threshold hit for 'Benchmark.StringConcat'");
        result.StandardOutput.Should().Contain("Mean threshold hit for 'Benchmark.StringJoin'");
    }

    [Fact]
    public async Task When_Mean_Threshold_Is_Hit_But_FailOnThresholdHit_Is_Not_Set_Should_Exit_With_Success()
    {
        // Arrange
        var baseline = TestDataPath.Resolve("report-01/Benchmark-report-full.json");
        var target = TestDataPath.Resolve("report-04/Benchmark-report-full.json");

        // Act
        var result = await ProcessRunner.RunAsync(
            "compare", "-b", baseline, "-t", target, "-tm", "5%");

        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.SUCCESS);
        result.StandardOutput.Should().Contain("THRESHOLD VIOLATIONS");
    }

    [Fact]
    public async Task When_Allocation_Threshold_Is_Hit_And_FailOnThresholdHit_Is_Set_Should_Exit_With_ThresholdHit_Code()
    {
        // Arrange
        var baseline = TestDataPath.Resolve("report-01/Benchmark-report-full.json");
        var target = TestDataPath.Resolve("report-04/Benchmark-report-full.json");


        // Act
        var result = await ProcessRunner.RunAsync(
            "compare", "-b", baseline, "-t", target, "-ta", "1kb", "-ft");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
        result.StandardOutput.Should().Contain("THRESHOLD VIOLATIONS");
    }

    [Fact]
    public async Task When_Mean_And_Allocation_Diffs_Do_Not_Exceed_Threshold_Should_Exit_With_Success()
    {
        // Arrange
        var baseline = TestDataPath.Resolve("report-01/Benchmark-report-full.json");
        var target = TestDataPath.Resolve("report-02/Benchmark-report-full.json");

        // Act
        var result = await ProcessRunner.RunAsync(
            "compare", "-b", baseline, "-t", target, "-tm", "10%", "-ta", "1kb", "-ft");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.SUCCESS);
    }

    // report-34 is report-30 with 'Parse' going from 0 B to 40 B and from 0 to some Gen0 collections
    [Theory]
    [InlineData("5%")]
    [InlineData("0b")]
    public async Task When_A_Zero_Allocation_Benchmark_Starts_Allocating_Should_Exit_With_ThresholdHit_Code(string threshold)
    {
        // Arrange
        var baseline = TestDataPath.Resolve("report-30");
        var target = TestDataPath.Resolve("report-34");


        // Act
        var result = await ProcessRunner.RunAsync("compare", "-b", baseline, "-t", target, "-ta", $"Demo.Benchmarks.ParserBenchmarks.Parse={threshold}", "-ft");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
        result.StandardOutput.Should().Contain("Allocation threshold hit for 'Demo.Benchmarks.ParserBenchmarks.Parse'");
        result.StandardOutput.Should().NotContain("()");
    }
}

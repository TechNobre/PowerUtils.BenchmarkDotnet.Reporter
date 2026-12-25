using System.IO;
using System.Threading.Tasks;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Helpers;

namespace PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Commands;

/// <summary>
/// A run that checked nothing must not look like a run that passed.
/// report-35 has a parameterized benchmark and no MemoryDiagnoser.
/// </summary>
public sealed class NothingCheckedTests
{
    [Theory]
    [InlineData("""{ "Benchmarks": [] }""")]
    [InlineData("""{ "name": "not a benchmark report" }""")]
    public async Task When_A_Report_Has_No_Benchmarks_Should_Exit_With_Error_Code(string content)
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var input = scratch.CombinePath("report.json");
        await File.WriteAllTextAsync(input, content, TestContext.Current.CancellationToken);


        // Act
        var gate = await ProcessRunner.RunAsync("gate", "-i", input);
        var compare = await ProcessRunner.RunAsync("compare", "-b", TestDataPath.Resolve("report-01"), "-t", input);


        // Assert
        gate.ExitCode.Should().Be(Constants.ExitCodes.ERROR);
        gate.StandardError.Should().Contain("No benchmarks found in");
        compare.ExitCode.Should().Be(Constants.ExitCodes.ERROR);
    }

    [Theory]
    [InlineData("-tm", "Demo.Typo*=1ns", "Mean threshold rule 'Demo.Typo*' matched no benchmark")]
    [InlineData("-ta", "1kb", "wasn't checked")]
    public async Task When_A_Threshold_Checks_Nothing_Should_Warn(string option, string threshold, string expectedWarning)
    {
        // Arrange
        var input = TestDataPath.Resolve("report-35");


        // Act
        var result = await ProcessRunner.RunAsync("gate", "-i", input, option, threshold, "-fw");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.WARNING);
        result.StandardOutput.Should().Contain(expectedWarning);
    }

    [Fact]
    public async Task When_A_Rule_Names_A_Parameterized_Method_Should_Check_All_Its_Variants()
    {
        // Arrange
        var input = TestDataPath.Resolve("report-35");


        // Act
        var result = await ProcessRunner.RunAsync("gate", "-i", input, "-tm", "Demo.Benchmarks.RepeatBenchmarks.Repeat=1ns");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
        result.StandardOutput.Should().Contain("Repeat(Size: 1)'");
        result.StandardOutput.Should().Contain("Repeat(Size: 10)'");
    }

    [Fact]
    public async Task When_A_Benchmark_Was_Removed_Should_Warn()
    {
        // Arrange
        var baseline = TestDataPath.Resolve("report-01");
        var target = TestDataPath.Resolve("report-03");


        // Act
        var result = await ProcessRunner.RunAsync("compare", "-b", baseline, "-t", target, "-fw");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.WARNING);
        result.StandardOutput.Should().Contain("is in the baseline but not in the target");
    }
}

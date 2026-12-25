using System.Threading.Tasks;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Helpers;

namespace PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Commands;

// report-38 is report-30 with another BenchmarkDotNet version and a debugger attached
public sealed class EnvironmentWarningsTests
{
    [Fact]
    public async Task When_The_BenchmarkDotNet_Version_And_Debugger_Differ_Should_Warn_For_Each_Benchmark()
    {
        // Act
        var result = await ProcessRunner.RunAsync([
            "compare",
            "-b", TestDataPath.Resolve("report-30"),
            "-t", TestDataPath.Resolve("report-38"),
            "-fw"]);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.WARNING);
        result.StandardOutput.Should().Contain("[Demo.Benchmarks.ParserBenchmarks.Join] BenchmarkDotNet Version is different: '0.15.8' != '0.15.1'");
        result.StandardOutput.Should().Contain("[Demo.Benchmarks.ParserBenchmarks.Join] The target report was executed with a debugger attached");
        result.StandardOutput.Split("BenchmarkDotNet Version is different").Length.Should().Be(4);
    }

    [Fact]
    public async Task When_The_Gate_Report_Was_Executed_With_A_Debugger_Should_Warn_For_Each_Benchmark()
    {
        // Act
        var result = await ProcessRunner.RunAsync([
            "gate",
            "-i", TestDataPath.Resolve("report-38"),
            "-fw"]);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.WARNING);
        result.StandardOutput.Should().Contain("[Demo.Benchmarks.ParserBenchmarks.Join] The report was executed with a debugger attached");
    }
}

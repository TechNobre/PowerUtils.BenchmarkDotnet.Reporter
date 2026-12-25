using System.IO;
using System.Threading.Tasks;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Helpers;

namespace PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Commands.Compare;

public sealed class CompareFailedBenchmarkTests
{
    private const string SAMPLE = """{ "Type": "T", "Method": "Crashes", "FullName": "N.T.Crashes", "Statistics": { "Mean": 10 } }""";
    private const string CRASHED_WITHOUT_MEMORY = """{ "Type": "T", "Method": "Crashes", "FullName": "N.T.Crashes", "Statistics": null }""";
    private const string CRASHED_WITH_MEMORY = """{ "Type": "T", "Method": "Crashes", "FullName": "N.T.Crashes", "Statistics": null, "Memory": { "TotalOperations": 0, "BytesAllocatedPerOperation": null } }""";


    private static async Task<string> _writeReportAsync(TempOutputDirectory scratch, string fileName, string benchmark)
    {
        var path = scratch.CombinePath(fileName);
        await File.WriteAllTextAsync(path,
            $$"""
            {
                "HostEnvironmentInfo": { "Configuration": "RELEASE" },
                "Benchmarks": [
                    { "Type": "T", "Method": "Works", "FullName": "N.T.Works", "Statistics": { "Mean": 10 } },
                    {{benchmark}}
                ]
            }
            """,
            TestContext.Current.CancellationToken);
        return path;
    }


    [Theory]
    [InlineData(CRASHED_WITHOUT_MEMORY)]
    [InlineData(CRASHED_WITH_MEMORY)]
    public async Task When_A_Target_Benchmark_Crashed_Should_Name_It_And_Exit_With_Error_Code(string crashed)
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var baseline = await _writeReportAsync(scratch, "baseline.json", SAMPLE);
        var target = await _writeReportAsync(scratch, "target.json", crashed);


        // Act
        var result = await ProcessRunner.RunAsync("compare", "-b", baseline, "-t", target);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.ERROR);
        result.StandardOutput.Should().Contain("FAILURES");
        result.StandardOutput.Should().Contain("N.T.Crashes");
        result.StandardOutput.Should().Contain("Works");
    }

    [Theory]
    [InlineData(CRASHED_WITHOUT_MEMORY)]
    [InlineData(CRASHED_WITH_MEMORY)]
    public async Task When_A_Baseline_Benchmark_Crashed_Should_Warn_And_Exit_With_Success(string crashed)
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var baseline = await _writeReportAsync(scratch, "baseline.json", crashed);
        var target = await _writeReportAsync(scratch, "target.json", SAMPLE);


        // Act
        var result = await ProcessRunner.RunAsync("compare", "-b", baseline, "-t", target);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.SUCCESS);
        result.StandardOutput.Should().Contain("WARNINGS");
        result.StandardOutput.Should().Contain("N.T.Crashes");
    }

    [Theory]
    [InlineData("report-31")] // With MemoryDiagnoser
    [InlineData("report-32")] // Without MemoryDiagnoser
    public async Task When_A_Real_Target_Report_Has_A_Crashed_Benchmark_Should_Name_It_And_Exit_With_Error_Code(string folder)
    {
        // Arrange
        var baseline = TestDataPath.Resolve("report-30");
        var target = TestDataPath.Resolve(folder);


        // Act
        var result = await ProcessRunner.RunAsync("compare", "-b", baseline, "-t", target);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.ERROR);
        result.StandardOutput.Should().Contain("'Demo.Benchmarks.ParserBenchmarks.Parse' has no results");
        result.StandardOutput.Should().NotContain("[REMOVED]");
    }

    [Theory]
    [InlineData("report-31")]
    [InlineData("report-32")]
    public async Task When_A_Real_Baseline_Report_Has_A_Crashed_Benchmark_Should_Warn_And_Exit_With_Success(string folder)
    {
        // Arrange
        var baseline = TestDataPath.Resolve(folder);
        var target = TestDataPath.Resolve("report-30");


        // Act
        var result = await ProcessRunner.RunAsync("compare", "-b", baseline, "-t", target);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.SUCCESS);
        result.StandardOutput.Should().Contain("Baseline benchmark 'Demo.Benchmarks.ParserBenchmarks.Parse' has no results");
        result.StandardOutput.Should().Contain("[NEW]");
    }
}

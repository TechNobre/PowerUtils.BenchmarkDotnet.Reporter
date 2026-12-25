using System.IO;
using System.Threading.Tasks;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Helpers;

namespace PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Commands.Gate;

public sealed class GateFailedBenchmarkTests
{
    private const string HEALTHY = """{ "Type": "T", "Method": "Works", "FullName": "N.T.Works", "Statistics": { "Mean": 10 } }""";
    private const string CRASHED_WITHOUT_MEMORY = """{ "Type": "T", "Method": "Crashes", "FullName": "N.T.Crashes", "Statistics": null }""";
    private const string CRASHED_WITH_MEMORY = """{ "Type": "T", "Method": "Crashes", "FullName": "N.T.Crashes", "Statistics": null, "Memory": { "TotalOperations": 0, "BytesAllocatedPerOperation": null } }""";


    private static async Task<string> _writeReportAsync(TempOutputDirectory scratch, string fileName, string benchmark)
    {
        var path = scratch.CombinePath(fileName);
        await File.WriteAllTextAsync(path,
            $$"""
            {
                "HostEnvironmentInfo": { "Configuration": "RELEASE" },
                "Benchmarks": [ {{HEALTHY}}, {{benchmark}} ]
            }
            """,
            TestContext.Current.CancellationToken);
        return path;
    }


    [Theory]
    [InlineData(CRASHED_WITHOUT_MEMORY)]
    [InlineData(CRASHED_WITH_MEMORY)]
    public async Task When_A_Benchmark_Crashed_Should_Name_It_And_Exit_With_Error_Code(string crashed)
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var input = await _writeReportAsync(scratch, "report.json", crashed);


        // Act
        var result = await ProcessRunner.RunAsync("gate", "-i", input);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.ERROR);
        result.StandardOutput.Should().Contain("FAILURES");
        result.StandardOutput.Should().Contain("N.T.Crashes");
        result.StandardOutput.Should().Contain("Works");
    }

    [Theory]
    [InlineData("report-31")] // With MemoryDiagnoser
    [InlineData("report-32")] // Without MemoryDiagnoser
    public async Task When_A_Real_Report_Has_A_Crashed_Benchmark_Should_Name_It_And_Exit_With_Error_Code(string folder)
    {
        // Arrange
        var input = TestDataPath.Resolve(folder);


        // Act
        var result = await ProcessRunner.RunAsync("gate", "-i", input);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.ERROR);
        result.StandardOutput.Should().Contain("'Demo.Benchmarks.ParserBenchmarks.Parse' has no results");
        result.StandardOutput.Should().Contain("Concat");
        result.StandardOutput.Should().Contain("Join");
    }

    [Theory]
    [InlineData("OneMeasurement-report-full.json")]
    [InlineData("TwoMeasurements-report-full.json")]
    public async Task When_A_Real_Report_Has_Less_Than_Three_Measurements_Should_Exit_With_Success(string file)
    {
        // Arrange
        var input = TestDataPath.Resolve($"report-33/{file}");


        // Act
        var result = await ProcessRunner.RunAsync("gate", "-i", input);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.SUCCESS);
        result.StandardOutput.Should().Contain("Parse");
        result.StandardOutput.Should().NotContain("FAILURES");
    }
}

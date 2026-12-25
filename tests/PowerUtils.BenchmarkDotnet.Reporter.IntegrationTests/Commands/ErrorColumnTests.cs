using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Helpers;

namespace PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Commands;

/// <summary>The error is the one BenchmarkDotNet shows: the margin of the confidence interval.</summary>
public sealed class ErrorColumnTests
{
    [Fact]
    public async Task When_Comparing_Should_Show_The_Error_Of_Both_Sides()
    {
        // Arrange
        using var output = new TempOutputDirectory();


        // Act
        var result = await ProcessRunner.RunAsync(
            "compare", "-b", TestDataPath.Resolve("report-36"), "-t", TestDataPath.Resolve("report-37"),
            "-f", "console", "-f", "markdown", "-f", "json", "-o", output.Path);


        // Assert
        var markdown = await File.ReadAllTextAsync(output.CombinePath("benchmark-comparison-report.md"), TestContext.Current.CancellationToken);
        result.StandardOutput.Should().Contain("Error").And.Contain("1.441 ns").And.Contain("6.044 ns");
        markdown.Should().Contain("Error").And.Contain("1.441 ns").And.Contain("6.044 ns");

        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(output.CombinePath("benchmark-comparison-report.json"), TestContext.Current.CancellationToken));
        var mean = json.RootElement.GetProperty("Comparisons")[0].GetProperty("Mean");
        mean.GetProperty("BaselineError").GetDecimal().Should().BePositive();
        mean.GetProperty("TargetError").GetDecimal().Should().BePositive();
        json.RootElement.GetProperty("Comparisons")[0].GetProperty("Allocated").TryGetProperty("BaselineError", out _).Should().BeFalse();
    }

    [Fact]
    public async Task When_Gating_Should_Show_The_Error()
    {
        // Arrange
        using var output = new TempOutputDirectory();


        // Act
        var result = await ProcessRunner.RunAsync(
            "gate", "-i", TestDataPath.Resolve("report-37"), "-f", "console", "-f", "markdown", "-f", "json", "-o", output.Path);


        // Assert
        var markdown = await File.ReadAllTextAsync(output.CombinePath("benchmark-gate-report.md"), TestContext.Current.CancellationToken);
        result.StandardOutput.Should().Contain("Error").And.Contain("6.044 ns");
        markdown.Should().Contain("Error").And.Contain("6.044 ns");

        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(output.CombinePath("benchmark-gate-report.json"), TestContext.Current.CancellationToken));
        json.RootElement.GetProperty("Results")[0].GetProperty("MeanError").GetDecimal().Should().BePositive();
    }

    [Fact]
    public async Task When_No_Report_Has_The_Error_Should_Not_Show_The_Column()
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var input = scratch.CombinePath("report.json");
        await File.WriteAllTextAsync(input, """{ "Benchmarks": [ { "Type": "T", "Method": "M", "FullName": "N.T.M", "Statistics": { "Mean": 10 } } ] }""", TestContext.Current.CancellationToken);


        // Act
        var result = await ProcessRunner.RunAsync("gate", "-i", input);


        // Assert
        result.StandardOutput.Should().NotContain("Error");
    }
}

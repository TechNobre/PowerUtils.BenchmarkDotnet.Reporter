using System.Collections.Generic;
using System.Threading.Tasks;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Helpers;

namespace PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Commands;

public sealed class ConfigurationWarningsTests
{
    private static readonly Dictionary<string, string?> _misspelledVariable = new()
    {
        // The right name is PBREPORTER_GATE__THRESHOLD_MEAN
        ["PBREPORTER_GATE__THRESHOLDMEAN"] = "1ns"
    };


    [Fact]
    public async Task When_An_EnvironmentVariable_Is_Unknown_Should_Warn()
    {
        // Act
        var result = await ProcessRunner.RunAsync(
            ["gate", "-i", TestDataPath.Resolve("report-10")],
            environmentVariables: _misspelledVariable);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.SUCCESS);
        result.StandardOutput.Should().Contain("Unknown environment variable 'PBREPORTER_GATE__THRESHOLDMEAN'");
    }

    [Fact]
    public async Task When_An_EnvironmentVariable_Is_Unknown_With_FailOnWarnings_Should_Exit_With_Warnings()
    {
        // Act
        var result = await ProcessRunner.RunAsync(
            ["compare", "-b", TestDataPath.Resolve("report-10"), "-t", TestDataPath.Resolve("report-10"), "-fw"],
            environmentVariables: _misspelledVariable);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.WARNING);
        result.StandardOutput.Should().Contain("Unknown environment variable 'PBREPORTER_GATE__THRESHOLDMEAN'");
    }

    [Fact]
    public async Task When_The_ConfigFile_Has_Mistakes_Should_Warn_About_Each_One()
    {
        // Act
        var result = await ProcessRunner.RunAsync([
            "gate",
            "-i", TestDataPath.Resolve("report-10"),
            "--config", TestDataPath.Resolve("config-mistakes.yml"),
            "-fw"]);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.WARNING);
        result.StandardOutput.Should().Contain("Unknown section 'gates' in the configuration file");
        result.StandardOutput.Should().Contain("'gate.thresholds' must be a list");
    }
}

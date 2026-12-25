using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Helpers;

namespace PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Commands;

/// <summary>
/// report-41 and report-42 have a benchmark going from 1 ns to 1.1 ns: 10% more, and significant, but 0.1 ns is
/// below what a processor can tell apart.
/// </summary>
public sealed class NoiseFloorMeanTests
{
    private const string BELOW_FLOOR = "Mean threshold not applied to 'Demo.Benchmarks.TinyBenchmarks.Add': the difference (0.1 ns) is below the noise floor";

    private static readonly string _baseline = TestDataPath.Resolve("report-41");
    private static readonly string _target = TestDataPath.Resolve("report-42");

    [Fact]
    public async Task When_The_Difference_Is_Below_The_Default_Noise_Floor_Mean_Should_Warn_Instead_Of_Hitting()
    {
        // Arrange & Act
        var result = await ProcessRunner.RunAsync("compare", "-b", _baseline, "-t", _target, "-tm", "5%");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.SUCCESS);
        result.StandardOutput.Should().Contain(BELOW_FLOOR + " (0.3 ns).");
    }

    [Theory]
    [InlineData("-nfm", "0")]
    [InlineData("--noise-floor-mean", "0ns")]
    [InlineData("-nfm", "0.05ns")]
    public async Task When_The_Noise_Floor_Mean_Is_Off_Or_Lower_Should_Hit_The_Threshold(string option, string value)
    {
        // Arrange & Act
        var result = await ProcessRunner.RunAsync("compare", "-b", _baseline, "-t", _target, "-tm", "5%", option, value);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
        result.StandardOutput.Should().NotContain("noise floor");
    }

    [Theory]
    [InlineData("noiseFloorMean: 0", null, null, Constants.ExitCodes.THRESHOLD_HIT)]
    [InlineData("noiseFloorMean: 0", "1ns", null, Constants.ExitCodes.SUCCESS)]
    [InlineData("noiseFloorMean: 1ns", "1ns", "0", Constants.ExitCodes.THRESHOLD_HIT)]
    public async Task When_The_Noise_Floor_Mean_Comes_From_Several_Sources_Should_Follow_The_Precedence(string yaml, string? environment, string? cli, int expected)
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var config = scratch.CombinePath("pbreporter.yml");
        await File.WriteAllTextAsync(config, $"compare:\n  {yaml}\n", TestContext.Current.CancellationToken);

        var variables = new Dictionary<string, string?> { ["PBREPORTER_COMPARE__NOISE_FLOOR_MEAN"] = environment };
        List<string> args = ["compare", "-b", _baseline, "-t", _target, "-tm", "5%", "--config", config];
        if(cli is not null)
        {
            args.AddRange(["-nfm", cli]);
        }


        // Act
        var result = await ProcessRunner.RunAsync([.. args], variables);


        // Assert
        result.ExitCode.Should().Be(expected);
    }

    [Theory]
    [InlineData("5%")]
    [InlineData("10b")]
    [InlineData("abc")]
    [InlineData("-1ns")]
    public async Task When_The_Noise_Floor_Mean_Is_Not_A_Time_Should_Exit_With_Error(string value)
    {
        // Arrange & Act
        var result = await ProcessRunner.RunAsync("compare", "-b", _baseline, "-t", _target, $"--noise-floor-mean={value}");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.ERROR);
        (result.StandardOutput + result.StandardError).Should().Contain($"The value '{value}' is not a valid noise floor.");
    }
}

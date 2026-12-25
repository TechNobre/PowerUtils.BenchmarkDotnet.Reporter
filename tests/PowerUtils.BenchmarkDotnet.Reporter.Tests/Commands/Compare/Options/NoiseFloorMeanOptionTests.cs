using System.CommandLine;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using static PowerUtils.BenchmarkDotnet.Reporter.Common.Configuration.PbReporterConfiguration;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Commands.Compare.Options;

public sealed class NoiseFloorMeanOptionTests
{
    private static CompareOptions _parse(string? configured, params string[] args)
    {
        var command = new Command("compare") { CompareOptions.NoiseFloorMeanOption, CompareOptions.MeanThresholdOption, CompareOptions.AllocationThresholdOption, CompareOptions.FormatsOption };
        return CompareOptions.Parse(command.Parse(args), new CompareConfigurationSection { NoiseFloorMean = configured });
    }


    [Theory]
    [InlineData(null, 0.3)]
    [InlineData("0", 0)]
    [InlineData("0ns", 0)]
    [InlineData("0.5ns", 0.5)]
    [InlineData("2us", 2000)]
    public void When_The_Noise_Floor_Mean_Is_Parsed_Should_Be_In_Nanoseconds(string? configured, double expected)
    {
        // Arrange & Act
        var options = _parse(configured);


        // Assert
        options.NoiseFloorMean.Should().Be((decimal)expected);
    }

    [Fact]
    public void When_The_Noise_Floor_Mean_Is_In_The_Command_Line_Should_Override_The_Configuration()
    {
        // Arrange & Act
        var options = _parse("5ns", "-nfm", "1ns");


        // Assert
        options.NoiseFloorMean.Should().Be(1);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("5%")]
    [InlineData("1b")]
    [InlineData("ns")]
    public void When_The_Noise_Floor_Mean_Is_Not_A_Time_Should_Throw(string value)
    {
        // Arrange & Act
        var act = () => _parse(value);


        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"The value '{value}' is not a valid noise floor. Use a time, such as 0.3ns, or 0 to turn it off.");
    }
}

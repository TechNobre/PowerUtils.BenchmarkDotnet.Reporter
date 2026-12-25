using PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Common.Reporting.BeautifyExtensions;

public static class PercentageBeautifyTests
{
    [Fact]
    public static void When_Percentage_Is_Null_Should_Return_Empty()
    {
        // Arrange
        decimal? memory = null;


        // Act
        var act = memory.BeautifyPercentage();


        // Assert
        act.Should().BeEmpty();
    }

    [Theory]
    [InlineData(1, "1%")]
    [InlineData(10.24, "10.24%")]
    [InlineData(10.2439, "10.24%")]
    [InlineData(10.249, "10.25%")]
    public static void From_Percentage(decimal percentage, string expected)
    {
        // Arrange & Act
        var act = percentage.BeautifyPercentage();


        // Assert
        act.Should().Be(expected);
    }
}

using PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Common.Reporting.BeautifyExtensions;

public static class CollectionsBeautifyTests
{
    [Fact]
    public static void When_Collections_Is_Null_Should_Return_Empty()
    {
        // Arrange
        decimal? collections = null;


        // Act
        var act = collections.BeautifyCollections();


        // Assert
        act.Should().BeEmpty();
    }

    [Theory]
    [InlineData("0", "0")]
    [InlineData("0.00667572021484375", "0.0067")]
    [InlineData("45156.25", "45156.25")]
    [InlineData("7968", "7968")]
    [InlineData("0.0001", "0.0001")]
    // Rounding these to 0 would say there were no collections
    [InlineData("0.0000033333333333333333333333", "<0.0001")]
    [InlineData("0.00004", "<0.0001")]
    public static void From_Collections(string collections, string expected)
    {
        // Arrange
        decimal? value = decimal.Parse(collections, System.Globalization.CultureInfo.InvariantCulture);


        // Act
        var act = value.BeautifyCollections();


        // Assert
        act.Should().Be(expected);
    }
}

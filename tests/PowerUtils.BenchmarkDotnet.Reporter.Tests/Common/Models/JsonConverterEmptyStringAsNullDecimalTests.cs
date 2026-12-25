using System;
using System.Text.Json;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Models;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Common.Models;

public sealed class JsonConverterEmptyStringAsNullDecimalTests
{
    [Theory]
    [InlineData("\"\"", null)]
    [InlineData("null", null)]
    [InlineData("1.5", 1.5)]
    public void When_Reading_An_Optional_Statistic_Should_Return_Its_Value_Or_Null(string json, double? expected)
    {
        // Arrange
        var content = $$"""{ "Skewness": {{json}} }""";


        // Act
        var act = JsonSerializer.Deserialize<BenchmarkReport.StatisticsRecord>(content);


        // Assert
        act!.Skewness.Should().Be((decimal?)expected);
    }

    [Theory]
    [InlineData("\"abc\"")]
    [InlineData("\"1.5\"")]
    [InlineData("true")]
    public void When_Reading_Something_Else_Than_A_Number_Or_Empty_Text_Should_Throw_JsonException(string json)
    {
        // Arrange
        var content = $$"""{ "Skewness": {{json}} }""";


        // Act
        Action act = () => JsonSerializer.Deserialize<BenchmarkReport.StatisticsRecord>(content);


        // Assert
        act.Should().Throw<JsonException>();
    }

    [Theory]
    [InlineData(null, "\"Skewness\":null")]
    [InlineData(1.5, "\"Skewness\":1.5")]
    public void When_Writing_An_Optional_Statistic_Should_Write_Its_Value_Or_Null(double? value, string expected)
    {
        // Arrange
        var statistics = new BenchmarkReport.StatisticsRecord { Skewness = (decimal?)value };


        // Act
        var act = JsonSerializer.Serialize(statistics);


        // Assert
        act.Should().Contain(expected);
    }
}

using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Commands.Compare;

public sealed class MannWhitneyTestTests
{
    // The expected values come from the exact distribution, calculated outside this code
    [Theory]
    [InlineData(new[] { 1, 2, 3, 4 }, new[] { 5, 6, 7, 8 }, 0.0285714)]
    [InlineData(new[] { 5, 6, 7, 8 }, new[] { 1, 2, 3, 4 }, 0.0285714)]
    [InlineData(new[] { 62, 75, 180, 48, 135 }, new[] { 70, 98, 160, 52, 150 }, 0.8412698)]
    [InlineData(new[] { 1, 2, 2, 3, 3 }, new[] { 3, 4, 4, 5, 5 }, 0.0238095)]
    [InlineData(new[] { 7, 7, 7, 7 }, new[] { 7, 7, 7, 7 }, 1)]
    public void When_The_Samples_Are_Small_Should_Return_The_Exact_P_Value(int[] baseline, int[] target, double expected)
    {
        // Act
        var result = MannWhitneyTest.PValue(_values(baseline), _values(target));


        // Assert
        result.Should().BeApproximately(expected, 0.000001);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(2, 6)]
    [InlineData(1, 39)]
    public void When_Not_Even_A_Complete_Separation_Could_Be_Significant_Should_Return_Null(int baselineSize, int targetSize)
    {
        // Act
        var result = MannWhitneyTest.PValue(
            _values(Enumerable.Range(0, baselineSize).ToArray()),
            _values(Enumerable.Range(100, targetSize).ToArray()));


        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void When_A_Sample_Is_Missing_Should_Return_Null()
    {
        // Act
        var result = MannWhitneyTest.PValue(null, _values([1, 2, 3, 4, 5]));


        // Assert
        result.Should().BeNull();
    }

    // Above 400 pairs the normal approximation is used
    [Theory]
    [InlineData(0, 1.0)]
    [InlineData(5, 0.042747)]
    [InlineData(30, 0.000000000030199)]
    public void When_The_Samples_Are_Large_Should_Approximate_The_P_Value(int shift, double expected)
    {
        // Arrange
        var baseline = _values(Enumerable.Range(1, 30).ToArray());
        var target = _values(Enumerable.Range(1 + shift, 30).ToArray());


        // Act
        var result = MannWhitneyTest.PValue(baseline, target);


        // Assert
        result.Should().BeApproximately(expected, expected * 0.01);
    }

    [Fact]
    public void When_Every_Value_Of_Two_Large_Samples_Is_The_Same_Should_Return_One()
    {
        // Arrange
        var values = _values(Enumerable.Repeat(7, 30).ToArray());


        // Act
        var result = MannWhitneyTest.PValue(values, values);


        // Assert
        result.Should().Be(1);
    }


    private static decimal[] _values(int[] values)
        => values.Select(v => (decimal)v).ToArray();
}

using PowerUtils.BenchmarkDotnet.Reporter.Common.Thresholds;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Common.Thresholds.NamespacesUtilsTests;

public sealed class IsMatchTests
{
    [Theory]
    [InlineData("Demo.Benchmarks.ArrayProcessorBenchmarks.Method", "Demo.Benchmarks.ArrayProcessorBenchmarks.Method")]
    [InlineData("demo.benchmarks.arrayprocessorbenchmarks.method", "Demo.Benchmarks.ArrayProcessorBenchmarks.Method")]
    [InlineData("Demo.*", "Demo.Benchmarks.ArrayProcessorBenchmarks.Method")]
    [InlineData("DEMO.*", "Demo.Benchmarks.ArrayProcessorBenchmarks.Method")]
    [InlineData("Demo.Benchmarks.*", "Demo.Benchmarks.ArrayProcessorBenchmarks.Method")]
    [InlineData("Demo.Benchmarks.ArrayProcessorBenchmarks.*", "Demo.Benchmarks.ArrayProcessorBenchmarks.Method")]
    public void IsMatch_ShouldReturn_True(string pattern, string fullName)
    {
        // Act
        var result = NamespacesUtils.IsMatch(pattern, fullName);


        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("Demo.*", "DemoApiFoo.Bar.Baz")]
    [InlineData("Demo.*", null)]
    [InlineData("Demo.*", "")]
    [InlineData("Demo.*", " ")]
    [InlineData("Demo.Benchmarks.ArrayProcessorBenchmarks.Method", "Demo.Benchmarks.ArrayProcessorBenchmarks.OtherMethod")]
    [InlineData("Demo.Benchmarks.ArrayProcessorBenchmarks.*", "Demo.Benchmarks.StringProcessorBenchmarks.Method")]
    public void IsMatch_ShouldReturn_False(string pattern, string? fullName)
    {
        // Act
        var result = NamespacesUtils.IsMatch(pattern, fullName);


        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("N.T.M", "N.T.M(Size: 10)", true)]
    [InlineData("n.t.m", "N.T.M(Size: 10)", true)]
    [InlineData("N.T.M(Size: 10)", "N.T.M(Size: 10)", true)]
    [InlineData("N.T.M(Size: 1)", "N.T.M(Size: 10)", false)]
    [InlineData("N.T.M", "N.T.Much(Size: 10)", false)]
    public void When_Matching_A_Parameterized_Benchmark_Should_Accept_The_Method_Name(string pattern, string fullName, bool expected)
    {
        // Act
        var act = NamespacesUtils.IsMatch(pattern, fullName);


        // Assert
        act.Should().Be(expected);
    }
}

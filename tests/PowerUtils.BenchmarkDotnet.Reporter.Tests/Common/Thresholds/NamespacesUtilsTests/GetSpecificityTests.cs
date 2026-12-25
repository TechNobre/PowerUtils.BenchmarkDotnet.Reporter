using PowerUtils.BenchmarkDotnet.Reporter.Common.Thresholds;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Common.Thresholds.NamespacesUtilsTests;

public sealed class GetSpecificityTests
{
    [Fact]
    public void GetSpecificity_ExactPattern_ShouldReturn_OneBelowMaxValue()
    {
        // Act
        var result = NamespacesUtils.GetSpecificity("Demo.Benchmarks.ArrayProcessorBenchmarks.Method");


        // Assert
        result.Should().Be(int.MaxValue - 1);
    }

    [Fact]
    public void GetSpecificity_WildcardPattern_ShouldReturn_LiteralPrefixLength()
    {
        // Act
        var shortPattern = NamespacesUtils.GetSpecificity("Demo.*");
        var longPattern = NamespacesUtils.GetSpecificity("Demo.Benchmarks.ArrayProcessorBenchmarks.*");


        // Assert
        shortPattern.Should().Be("Demo.".Length);
        longPattern.Should().Be("Demo.Benchmarks.ArrayProcessorBenchmarks.".Length);
        longPattern.Should().BeGreaterThan(shortPattern);
    }

    [Fact]
    public void When_Comparing_Specificity_Should_Prefer_Parameters_Then_Method_Then_Wildcard()
    {
        // Act & Assert
        NamespacesUtils.GetSpecificity("N.T.M(Size: 10)")
            .Should().BeGreaterThan(NamespacesUtils.GetSpecificity("N.T.M"));
        NamespacesUtils.GetSpecificity("N.T.M")
            .Should().BeGreaterThan(NamespacesUtils.GetSpecificity("N.T.M(Size: *"));
    }
}

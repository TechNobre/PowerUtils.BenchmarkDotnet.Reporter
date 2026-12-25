using System;
using System.Collections.Generic;
using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using static PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models.ComparerReport;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Commands.Compare.CompareValidatorTests;

public sealed class EvaluateThresholdsTests
{
    private readonly CompareValidator _validator = new();


    private static List<KeyValuePair<string, string>> _global(string value)
        => [new KeyValuePair<string, string>("*", value)];

    private static List<KeyValuePair<string, string>> _rules(params (string Pattern, string Value)[] rules)
        => Array.ConvertAll(rules, rule => new KeyValuePair<string, string>(rule.Pattern, rule.Value)).ToList();

    private static readonly List<KeyValuePair<string, string>> _none = [];


    [Fact]
    public void When_Has_Invalid_Mean_Threshold_Should_Throw_Exception()
    {
        // Arrange
        var report = new ComparerReport();


        // Act
        Action act = () => _validator.EvaluateThresholds(report, _global("invalid"), _none);


        // Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void When_Has_Invalid_Allocation_Threshold_Should_Throw_Exception()
    {
        // Arrange
        var report = new ComparerReport();


        // Act
        Action act = () => _validator.EvaluateThresholds(report, _none, _global("invalid"));


        // Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void When_Has_Invalid_Scoped_Mean_Threshold_Should_Throw_Exception()
    {
        // Arrange
        var report = new ComparerReport();


        // Act
        Action act = () => _validator.EvaluateThresholds(report, _rules(("My.Namespace.*", "invalid")), _none);


        // Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void When_Diffs_Exceed_Percentage_Thresholds_Should_Register_Hits()
    {
        // Arrange
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "T",
            Name = "test hit",
            FullName = "test hit",
            Mean = MetricComparison.CalculateExecutionTime(12, 1200),
            Allocated = MetricComparison.CalculateMemoryUsage(120, 120000)
        });
        report.Add(new Comparison
        {
            Type = "T",
            Name = "test equals",
            FullName = "test equals",
            Mean = MetricComparison.CalculateExecutionTime(45, 45),
            Allocated = MetricComparison.CalculateMemoryUsage(1234, 1234)
        });


        // Act
        _validator.EvaluateThresholds(report, _global("10%"), _global("11%"));


        // Assert
        report.HitThresholds.Should().Contain("Mean threshold hit for 'test hit'");
        report.HitThresholds.Should().Contain("Allocation threshold hit for 'test hit'");
    }

    [Fact]
    public void Should_Register_Thrashold_Values_Above_Setted_UnitThrashold()
    {
        // Arrange
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "T",
            Name = "test hit",
            FullName = "test hit",
            Mean = MetricComparison.CalculateExecutionTime(12, 1200),
            Allocated = MetricComparison.CalculateMemoryUsage(120, 120000)
        });


        // Act
        _validator.EvaluateThresholds(report, _global("5ns"), _global("5B"));


        // Assert
        report.HitThresholds.Should().Contain("Mean threshold hit for 'test hit'");
        report.HitThresholds.Should().Contain("Allocation threshold hit for 'test hit'");
    }

    [Fact]
    public void When_Diff_Is_Exactly_Equal_To_Percentage_Threshold_Should_Not_Register_Hit()
    {
        // Arrange
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "T",
            Name = "test equal to threshold",
            FullName = "test equal to threshold",
            Mean = MetricComparison.CalculateExecutionTime(100, 110)
        });


        // Act
        _validator.EvaluateThresholds(report, _global("10%"), _none);


        // Assert
        report.HitThresholds.Should().BeEmpty();
    }

    [Fact]
    public void When_Diff_Is_Exactly_Equal_To_Unit_Threshold_Should_Not_Register_Hit()
    {
        // Arrange
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "T",
            Name = "test equal to threshold",
            FullName = "test equal to threshold",
            Mean = MetricComparison.CalculateExecutionTime(10, 15)
        });


        // Act
        _validator.EvaluateThresholds(report, _global("5ns"), _none);


        // Assert
        report.HitThresholds.Should().BeEmpty();
    }

    [Fact]
    public void When_Threshold_Is_Unit_Based_Should_Not_Evaluate_Percentage_Diff()
    {
        // Arrange
        // Absolute diff (1ns) is below the 5ns threshold, but the percentage diff (10%) would exceed
        // a value of 5 if it were (incorrectly) evaluated as a percentage.
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "T",
            Name = "test unit only",
            FullName = "test unit only",
            Mean = MetricComparison.CalculateExecutionTime(10, 11)
        });


        // Act
        _validator.EvaluateThresholds(report, _global("5ns"), _none);


        // Assert
        report.HitThresholds.Should().BeEmpty();
    }

    [Fact]
    public void When_Threshold_Is_Percentage_Based_Should_Not_Evaluate_Absolute_Diff()
    {
        // Arrange
        // Percentage diff (1%) is below the 5% threshold, but the absolute diff (10ns) would exceed
        // a value of 5 if it were (incorrectly) evaluated as an absolute difference.
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "T",
            Name = "test percentage only",
            FullName = "test percentage only",
            Mean = MetricComparison.CalculateExecutionTime(1000, 1010)
        });


        // Act
        _validator.EvaluateThresholds(report, _global("5%"), _none);


        // Assert
        report.HitThresholds.Should().BeEmpty();
    }

    [Fact]
    public void When_Scoped_Rule_Matches_Should_Override_Global_Threshold()
    {
        // Arrange
        // Global 50% is loose enough to not hit; the scoped 5% rule for this FullName is tight and should hit instead.
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "T",
            Name = "Method",
            FullName = "Demo.Benchmarks.ArrayProcessorBenchmarks.Method",
            Mean = MetricComparison.CalculateExecutionTime(100, 110)
        });

        var rules = _rules(
            ("*", "50%"),
            ("Demo.Benchmarks.ArrayProcessorBenchmarks.*", "5%"));


        // Act
        _validator.EvaluateThresholds(report, rules, _none);


        // Assert
        report.HitThresholds.Should()
            .Contain("Mean threshold hit for 'Demo.Benchmarks.ArrayProcessorBenchmarks.Method' (rule: Demo.Benchmarks.ArrayProcessorBenchmarks.*)");
    }

    [Fact]
    public void When_No_Scoped_Rule_Matches_Should_Fallback_To_Global_Threshold()
    {
        // Arrange
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "T",
            Name = "Method",
            FullName = "Demo.Benchmarks.StringProcessorBenchmarks.Method",
            Mean = MetricComparison.CalculateExecutionTime(100, 110)
        });

        var rules = _rules(
            ("*", "5%"),
            ("Demo.Benchmarks.ArrayProcessorBenchmarks.*", "50%"));


        // Act
        _validator.EvaluateThresholds(report, rules, _none);


        // Assert
        report.HitThresholds.Should()
            .Contain("Mean threshold hit for 'Demo.Benchmarks.StringProcessorBenchmarks.Method'");
    }

    [Fact]
    public void When_Multiple_Scoped_Rules_Match_Should_Use_Most_Specific()
    {
        // Arrange
        // The exact method rule (2%) is more specific than the class wildcard (50%) and should win, causing a hit.
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "T",
            Name = "Method",
            FullName = "Demo.Benchmarks.ArrayProcessorBenchmarks.Method",
            Mean = MetricComparison.CalculateExecutionTime(100, 110)
        });

        var rules = _rules(
            ("Demo.Benchmarks.ArrayProcessorBenchmarks.*", "50%"),
            ("Demo.Benchmarks.ArrayProcessorBenchmarks.Method", "2%"));


        // Act
        _validator.EvaluateThresholds(report, rules, _none);


        // Assert
        report.HitThresholds.Should()
            .Contain("Mean threshold hit for 'Demo.Benchmarks.ArrayProcessorBenchmarks.Method' (rule: Demo.Benchmarks.ArrayProcessorBenchmarks.Method)");
    }

    [Fact]
    public void When_No_Threshold_Configured_Should_Not_Register_Hits()
    {
        // Arrange
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "T",
            Name = "Method",
            FullName = "Demo.Benchmarks.ArrayProcessorBenchmarks.Method",
            Mean = MetricComparison.CalculateExecutionTime(1, 1000)
        });


        // Act
        _validator.EvaluateThresholds(report, _none, _none);


        // Assert
        report.HitThresholds.Should().BeEmpty();
    }

    [Fact]
    public void When_A_Comparison_Matches_No_Configured_Rule_Should_Skip_It_Without_Registering_Hit()
    {
        // Arrange
        // Only a scoped rule for StringProcessorBenchmarks is configured (no catch-all '*' rule), so the
        // ArrayProcessorBenchmarks comparison matches nothing and must be skipped rather than evaluated.
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "T",
            Name = "Method",
            FullName = "Demo.Benchmarks.ArrayProcessorBenchmarks.Method",
            Mean = MetricComparison.CalculateExecutionTime(1, 1000)
        });

        var rules = _rules(("Demo.Benchmarks.StringProcessorBenchmarks.*", "1ns"));


        // Act
        _validator.EvaluateThresholds(report, rules, _none);


        // Assert
        report.HitThresholds.Should().BeEmpty();
    }

    [Theory]
    [InlineData("5%", 0.3)]
    [InlineData("0.05ns", 0.3)]
    [InlineData("5%", 0.1001)]
    public void When_The_Difference_Is_Below_The_Noise_Floor_Mean_Should_Warn_Instead_Of_Hitting(string threshold, double floor)
    {
        // Arrange
        var report = _reportWithMean(1, 1.1m, 0.001);


        // Act
        _validator.EvaluateThresholds(report, _global(threshold), _none, (decimal)floor);


        // Assert
        report.HitThresholds.Should().BeEmpty();
        report.Warnings.Should().ContainSingle()
            .Which.Should().StartWith("Mean threshold not applied to 'N.T.Method': the difference (0.1 ns) is below the noise floor (");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.05)]
    [InlineData(0.1)] // A difference of exactly the floor counts
    public void When_The_Difference_Reaches_The_Noise_Floor_Mean_Should_Hit(double floor)
    {
        // Arrange
        var report = _reportWithMean(1, 1.1m, 0.001);


        // Act
        _validator.EvaluateThresholds(report, _global("5%"), _none, (decimal)floor);


        // Assert
        report.HitThresholds.Should().ContainSingle();
        report.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void When_The_Difference_Is_Below_The_Noise_Floor_Mean_Should_Not_Also_Warn_About_The_Measurements()
    {
        // Arrange
        var report = _reportWithMean(1, 1.1m, null);


        // Act
        _validator.EvaluateThresholds(report, _global("5%"), _none, 0.3m);


        // Assert
        report.Warnings.Should().ContainSingle()
            .Which.Should().Contain("noise floor");
    }

    [Fact]
    public void When_There_Is_A_Noise_Floor_Mean_Should_Not_Apply_It_To_Allocations()
    {
        // Arrange
        var report = _reportWithMean(100, 100, null);


        // Act
        _validator.EvaluateThresholds(report, _none, _global("5%"), 1000m);


        // Assert
        report.HitThresholds.Should().ContainSingle();
    }

    private static ComparerReport _reportWithMean(decimal baseline, decimal target, double? pValue)
    {
        var report = _reportWith(baseline, target, 40, 80);
        report.Comparisons[0].Mean = MetricComparison.CalculateExecutionTime(baseline, target, pValue);
        return report;
    }

    [Theory]
    [InlineData(0.05)]
    [InlineData(0.8412698)]
    public void When_The_Difference_Is_Not_Significant_Should_Warn_Instead_Of_Hitting(double pValue)
    {
        // Arrange
        var report = _reportWithMean(100, 106, pValue);


        // Act
        _validator.EvaluateThresholds(report, _global("5%"), _none);


        // Assert
        report.HitThresholds.Should().BeEmpty();
        report.Warnings.Should().ContainSingle()
            .Which.Should().StartWith("Mean threshold not applied to 'N.T.Method': the difference is not significant (p = 0.");
    }

    [Theory]
    [InlineData("5%")]
    [InlineData("5ns")]
    public void When_The_Difference_Is_Significant_Should_Hit_Without_Warning(string threshold)
    {
        // Arrange
        var report = _reportWithMean(100, 106, 0.0499);


        // Act
        _validator.EvaluateThresholds(report, _global(threshold), _none);


        // Assert
        report.HitThresholds.Should().ContainSingle();
        report.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void When_The_Noise_Cant_Be_Checked_Should_Hit_And_Warn()
    {
        // Arrange
        var report = _reportWithMean(100, 106, null);


        // Act
        _validator.EvaluateThresholds(report, _global("5%"), _none);


        // Assert
        report.HitThresholds.Should().ContainSingle();
        report.Warnings.Should().ContainSingle()
            .Which.Should().Be("Noise of 'N.T.Method' wasn't checked: there are too few measurements.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.9)]
    public void When_The_Mean_Is_Within_The_Threshold_Should_Not_Warn_About_Noise(double? pValue)
    {
        // Arrange
        var report = _reportWithMean(100, 104, pValue);


        // Act
        _validator.EvaluateThresholds(report, _global("5%"), _none);


        // Assert
        report.HitThresholds.Should().BeEmpty();
        report.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void When_The_Mean_Is_Noise_Should_Still_Check_The_Allocation()
    {
        // Arrange
        var report = _reportWithMean(100, 106, 0.9);


        // Act
        _validator.EvaluateThresholds(report, _global("5%"), _global("5%"));


        // Assert
        report.HitThresholds.Should().ContainSingle()
            .Which.Should().StartWith("Allocation threshold hit");
    }

    private static ComparerReport _reportWith(decimal? baselineMean, decimal? targetMean, decimal? baselineBytes, decimal? targetBytes)
    {
        var report = new ComparerReport();
        report.Add(new Comparison
        {
            Type = "Type",
            Name = "Method",
            FullName = "N.T.Method",
            Mean = MetricComparison.CalculateExecutionTime(baselineMean, targetMean),
            Allocated = MetricComparison.CalculateMemoryUsage(baselineBytes, targetBytes)
        });
        return report;
    }

    [Theory]
    [InlineData("5%")]
    [InlineData("1000000%")]
    [InlineData("0%")]
    [InlineData("0b")]
    public void When_Allocation_Grows_From_Zero_Should_Register_A_Hit(string threshold)
    {
        // Arrange
        var report = _reportWith(10, 10, 0, 40);


        // Act
        _validator.EvaluateThresholds(report, _none, _global(threshold));


        // Assert
        report.HitThresholds.Should().ContainSingle();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(null, 40)] // New
    [InlineData(40, null)] // Removed
    public void When_Allocation_Didnt_Grow_Should_Not_Register_A_Hit(int? baselineBytes, int? targetBytes)
    {
        // Arrange
        var report = _reportWith(10, 10, baselineBytes, targetBytes);


        // Act
        _validator.EvaluateThresholds(report, _none, _global("0%"));


        // Assert
        report.HitThresholds.Should().BeEmpty();
    }

    [Fact]
    public void When_Mean_Grows_From_Zero_Should_Not_Register_A_Percentage_Hit()
    {
        // Arrange
        // BenchmarkDotNet can report a mean of 0 for a method it can't tell apart from the overhead,
        // so anything above it is noise.
        var report = _reportWith(0, 1, 40, 40);


        // Act
        _validator.EvaluateThresholds(report, _global("5%"), _none);


        // Assert
        report.HitThresholds.Should().BeEmpty();
    }

    [Fact]
    public void When_A_Rule_Matches_No_Benchmark_Should_Warn()
    {
        // Arrange
        var report = _reportWith(10, 10, 40, 40);


        // Act
        _validator.EvaluateThresholds(report, _rules(("N.Typo*", "1ns")), _none);


        // Assert
        report.Warnings.Should().ContainSingle()
            .Which.Should().Be("Mean threshold rule 'N.Typo*' matched no benchmark with results.");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(40, null)]
    [InlineData(null, 40)]
    public void When_A_Matched_Benchmark_Lacks_The_Metric_Should_Warn(int? baselineBytes, int? targetBytes)
    {
        // Arrange
        var report = _reportWith(10, 10, baselineBytes, targetBytes);


        // Act
        _validator.EvaluateThresholds(report, _none, _global("1kb"));


        // Assert
        report.Warnings.Should().ContainSingle()
            .Which.Should().Be("Allocation of 'N.T.Method' wasn't checked: there is no value to compare.");
    }

    [Theory]
    [InlineData(null, 10)] // New
    [InlineData(10, null)] // Removed
    public void When_The_Benchmark_Is_Only_On_One_Side_Should_Not_Warn(int? baselineMean, int? targetMean)
    {
        // Arrange
        var report = _reportWith(baselineMean, targetMean, null, null);


        // Act
        _validator.EvaluateThresholds(report, _global("1s"), _global("1kb"));


        // Assert
        report.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void When_A_Rule_Is_Overridden_By_A_More_Specific_One_Should_Not_Warn()
    {
        // Arrange
        var report = _reportWith(10, 10, 40, 40);


        // Act
        _validator.EvaluateThresholds(report, _rules(("*", "1s"), ("N.T.Method", "2s")), _none);


        // Assert
        report.Warnings.Should().BeEmpty();
    }
}

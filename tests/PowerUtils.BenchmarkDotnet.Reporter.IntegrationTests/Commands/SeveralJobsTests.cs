using System.IO;
using System.Linq;
using System.Threading.Tasks;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Helpers;

namespace PowerUtils.BenchmarkDotnet.Reporter.IntegrationTests.Commands;

/// <summary>
/// The same benchmark can run in several jobs or runtimes: all of them have to be checked.
/// report-36 has one benchmark in two jobs, 'Short' and 'Long'. report-37 is the same after a regression.
/// </summary>
public sealed class SeveralJobsTests
{
    private const string RELEASE = """
        "HostEnvironmentInfo": { "Configuration": "RELEASE" }
        """;

    [Theory]
    [InlineData(10, 1000)]
    [InlineData(1000, 10)]
    public async Task When_Only_One_Job_Is_Slow_Should_Hit_The_Threshold_Whatever_The_Order(int first, int second)
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var input = await _report(scratch, "report", ("A", first), ("B", second));
        var slowJob = first > second ? "A" : "B";


        // Act
        var result = await ProcessRunner.RunAsync("gate", "-i", input, "-tm", "N.T.M=100ns");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
        result.StandardOutput.Should().Contain($"threshold hit for 'N.T.M [{slowJob}]'");
    }

    [Fact]
    public async Task When_Comparing_Should_Pair_Each_Job_With_The_Same_Job()
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var baseline = await _report(scratch, "baseline", ("A", 10), ("B", 1000));
        var target = await _report(scratch, "target", ("B", 1000), ("A", 20));


        // Act
        var result = await ProcessRunner.RunAsync("compare", "-b", baseline, "-t", target, "-tm", "50%", "-ft");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
        result.StandardOutput.Should().Contain("'N.T.M [A]'");
        result.StandardOutput.Should().NotContain("'N.T.M [B]'");
    }

    [Fact]
    public async Task When_The_Only_Job_Changed_Should_Still_Compare_The_Benchmark()
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var baseline = await _report(scratch, "baseline", ("A", 10));
        var target = await _report(scratch, "target", ("B", 20));


        // Act
        var result = await ProcessRunner.RunAsync("compare", "-b", baseline, "-t", target, "-tm", "50%", "-ft", "-fw");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
        result.StandardOutput.Should().NotContain("is in the baseline but not in the target");
        result.StandardOutput.Should().NotContain("Job");
    }

    [Fact]
    public async Task When_A_Job_Was_Replaced_Should_Warn_About_The_Removed_One()
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var baseline = await _report(scratch, "baseline", ("A", 10), ("B", 10));
        var target = await _report(scratch, "target", ("A", 10), ("C", 10));


        // Act
        var result = await ProcessRunner.RunAsync("compare", "-b", baseline, "-t", target, "-fw");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.WARNING);
        result.StandardOutput.Should().Contain("Benchmark 'N.T.M [B]' is in the baseline but not in the target");
        result.StandardOutput.Should().Contain("[NEW]");
    }

    [Fact]
    public async Task When_One_Job_Failed_Should_Name_It()
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var input = await _report(scratch, "report", ("A", 10), ("B", null));


        // Act
        var result = await ProcessRunner.RunAsync("gate", "-i", input);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.ERROR);
        result.StandardOutput.Should().Contain("Benchmark 'N.T.M [B]' has no results");
    }

    [Fact]
    public async Task When_The_Same_Job_Has_Different_Results_Should_Exit_With_Error_Code()
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        await _report(scratch, "old", ("A", 10));
        var current = await _report(scratch, "new", ("A", 20));


        // Act
        var result = await ProcessRunner.RunAsync("gate", "-i", Path.GetDirectoryName(current)!);


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.ERROR);
        result.StandardError.Should().Contain("has different results");
        result.StandardError.Should().Contain("old.json").And.Contain("new.json");
    }

    [Fact]
    public async Task When_Names_Differ_Only_In_Case_Should_Check_Both()
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var input = scratch.CombinePath("report.json");
        await File.WriteAllTextAsync(
            input,
            $$"""{ {{RELEASE}}, "Benchmarks": [ {{_benchmark("N.T.M(a)", "DefaultJob", 10)}}, {{_benchmark("N.T.M(A)", "DefaultJob", 1000)}} ] }""",
            TestContext.Current.CancellationToken);


        // Act
        var result = await ProcessRunner.RunAsync("gate", "-i", input, "-tm", "100ns");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
    }

    [Fact]
    public async Task When_A_Real_Report_Has_Two_Jobs_Should_Report_Both()
    {
        // Arrange
        var input = TestDataPath.Resolve("report-36");


        // Act
        var result = await ProcessRunner.RunAsync("gate", "-i", input, "-tm", "1ns");


        // Assert
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
        result.StandardOutput.Should().Contain("JoinBenchmarks.Join [Short]'").And.Contain("JoinBenchmarks.Join [Long]'");
    }


    [Fact]
    public async Task When_Real_Reports_With_Two_Jobs_Are_Compared_Should_Check_Each_Job()
    {
        // Arrange
        var baseline = TestDataPath.Resolve("report-36");
        var target = TestDataPath.Resolve("report-37");


        // Act
        var result = await ProcessRunner.RunAsync("compare", "-b", baseline, "-t", target, "-tm", "10%", "-ta", "10%", "-ft", "-fw");


        // Assert
        result.StandardOutput.Should().Contain("0.0067").And.NotContain("0.00667572021484375");
        result.ExitCode.Should().Be(Constants.ExitCodes.THRESHOLD_HIT);
        result.StandardOutput.Should().Contain("Allocation threshold hit for 'Demo.Benchmarks.JoinBenchmarks.Join [Short]'");
        result.StandardOutput.Should().Contain("Allocation threshold hit for 'Demo.Benchmarks.JoinBenchmarks.Join [Long]'");
        // Only the 'Short' job became more than 10% slower
        result.StandardOutput.Should().Contain("Mean threshold hit for 'Demo.Benchmarks.JoinBenchmarks.Join [Short]'");
        result.StandardOutput.Should().NotContain("Mean threshold hit for 'Demo.Benchmarks.JoinBenchmarks.Join [Long]'");
    }


    private static async Task<string> _report(TempOutputDirectory scratch, string name, params (string Job, int? Mean)[] jobs)
    {
        var benchmarks = jobs.Select(j => _benchmark("N.T.M", $"{j.Job}(IterationCount=3)", j.Mean));
        var path = scratch.CombinePath($"{name}.json");
        await File.WriteAllTextAsync(path, $$"""{ {{RELEASE}}, "Benchmarks": [ {{string.Join(",", benchmarks)}} ] }""", TestContext.Current.CancellationToken);
        return path;
    }

    private static string _benchmark(string fullName, string job, int? mean)
    {
        var statistics = mean is null ? "null" : $$"""{ "Mean": {{mean}} }""";
        return $$"""{ "DisplayInfo": "T.M: {{job}}", "Type": "T", "Method": "M", "FullName": "{{fullName}}", "Statistics": {{statistics}} }""";
    }

    [Fact]
    public async Task When_The_Environment_Differs_Should_Name_The_Job_In_Each_Warning()
    {
        // Arrange
        using var scratch = new TempOutputDirectory();
        var baseline = await _report(scratch, "baseline", ("A", 10), ("B", 10));
        var target = await _report(scratch, "target", ("A", 10), ("B", 10));
        await File.WriteAllTextAsync(
            target,
            (await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken)).Replace("\"RELEASE\"", "\"RELEASE\", \"OsVersion\": \"Other\""),
            TestContext.Current.CancellationToken);


        // Act
        var result = await ProcessRunner.RunAsync("compare", "-b", baseline, "-t", target);


        // Assert
        result.StandardOutput.Should().Contain("[N.T.M [A]] OS Version is different");
        result.StandardOutput.Should().Contain("[N.T.M [B]] OS Version is different");
    }
}

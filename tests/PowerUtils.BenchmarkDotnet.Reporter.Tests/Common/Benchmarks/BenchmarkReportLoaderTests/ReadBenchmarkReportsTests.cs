using System;
using System.IO;
using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Benchmarks;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Common.Benchmarks.BenchmarkReportLoaderTests;

public sealed class ReadBenchmarkReportsTests : IDisposable
{
    private readonly string _tempDirectory;


    public ReadBenchmarkReportsTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDirectory);
    }

    public void Dispose()
    {
        if(Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, true);
        }
    }


    [Fact]
    public void When_Json_Only_Contains_Two_Benchmark_Should_Return_Two_Record()
    {
        // Arrange
        var path = Path.GetFullPath(Path.Combine("test-data", "report-01", "Benchmark-report-full.json"));


        // Act
        var act = BenchmarkReportLoader.ReadBenchmarkReports(path);


        // Assert
        act.Count.Should().Be(2);
        act.Should().Contain(b => b.FullName == "Benchmark.StringConcat");
        act.Should().Contain(b => b.FullName == "Benchmark.StringJoin");
    }

    [Fact]
    public void When_Folder_Contains_More_Than_One_Report_Should_Return_All_Benchmarks_From_All_Jsons()
    {
        // Arrange
        var path = Path.GetFullPath(Path.Combine("test-data", "report-11"));


        // Act
        var act = BenchmarkReportLoader.ReadBenchmarkReports(path);


        // Assert
        act.Count.Should().Be(2);
        act.Should().Contain(b => b.FullName == "Demo.Benchmarks.ArrayProcessorBenchmarks.GenerateArray");
        act.Should().Contain(b => b.FullName == "Demo.Benchmarks.StringProcessorBenchmarks.GenerateString");
    }

    [Fact]
    public void When_Folder_Contains_Brief_And_Full_Report_Should_Deduplicate_And_Return_One_Of_Each_Benchmark()
    {
        // Arrange
        var path = Path.GetFullPath(Path.Combine("test-data", "report-21"));


        // Act
        var act = BenchmarkReportLoader.ReadBenchmarkReports(path);


        // Assert
        act.Count.Should().Be(2);
        act.Should().Contain(b => b.FullName == "Demo.Benchmarks.ArrayProcessorBenchmarks.GenerateArray");
        act.Should().Contain(b => b.FullName == "Demo.Benchmarks.StringProcessorBenchmarks.GenerateString");
    }

    [Fact]
    public void When_Json_Doesnt_Have_Benchmarks_Property_Should_Throw_DomainException()
    {
        // Arrange
        var filePath = Path.Combine(_tempDirectory, $"{Guid.NewGuid()}{BenchmarkReportLoader.REPORT_FILE_ENDS}");
        File.WriteAllText(
            filePath,
            """
            {
                "Title": "Benchmark-without-benchmarks"
            }
            """);


        // Act
        Action act = () => BenchmarkReportLoader.ReadBenchmarkReports(filePath);


        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("No benchmarks found in*");
    }

    [Theory]
    [InlineData(2, 2, 3, 4, 5, 6)]
    [InlineData(1, 9, 3, 4, 5, 6)]
    [InlineData(1, 2, 9, 4, 5, 6)]
    [InlineData(1, 2, 3, 9, 5, 6)]
    [InlineData(1, 2, 3, 4, 9, 6)]
    [InlineData(1, 2, 3, 4, 5, 9)]
    public void When_The_Same_Job_Has_Different_Results_Should_Throw_DomainException(int mean, int bytes, int gen0, int gen1, int gen2, int operations)
    {
        // Arrange
        var path = _writeReport(_json("A", 1, 2, 3, 4, 5, 6), _json("A", mean, bytes, gen0, gen1, gen2, operations));


        // Act
        var act = () => BenchmarkReportLoader.ReadBenchmarkReports(path);


        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Benchmark 'N.T.M' has different results that can't be told apart in *ToString()*");
        File.Delete(path);
    }

    [Fact]
    public void When_The_Same_Job_Has_Equal_Results_Should_Return_It_Once()
    {
        // Arrange
        var path = _writeReport(_json("A", 1, 2, 3, 4, 5, 6), _json("A", 1, 2, 3, 4, 5, 6));


        // Act
        var act = BenchmarkReportLoader.ReadBenchmarkReports(path);


        // Assert
        act.Should().ContainSingle().Which.Job.Should().BeNull();
        File.Delete(path);
    }

    [Fact]
    public void When_A_Benchmark_Has_Several_Jobs_Should_Return_All_Of_Them()
    {
        // Arrange
        var path = _writeReport(_json("A", 1, 2, 3, 4, 5, 6), _json("B", 1, 2, 3, 4, 5, 6));


        // Act
        var act = BenchmarkReportLoader.ReadBenchmarkReports(path);


        // Assert
        act.Select(b => b.Job).Should().Equal("A", "B");
        File.Delete(path);
    }


    private static string _json(string job, int mean, int bytes, int gen0, int gen1, int gen2, int operations)
        => $$"""
            {
                "FullName": "N.T.M",
                "DisplayInfo": "T.M: {{job}}",
                "Statistics": { "Mean": {{mean}} },
                "Memory": { "BytesAllocatedPerOperation": {{bytes}}, "Gen0Collections": {{gen0}}, "Gen1Collections": {{gen1}}, "Gen2Collections": {{gen2}}, "TotalOperations": {{operations}} }
            }
            """;

    private static string _writeReport(params string[] benchmarks)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        File.WriteAllText(path, $$"""{ "Benchmarks": [ {{string.Join(",", benchmarks)}} ] }""");
        return path;
    }

    [Fact]
    public void When_The_Different_Results_Are_In_Two_Files_Should_Name_Both()
    {
        // Arrange
        var folder = Directory.CreateTempSubdirectory().FullName;
        File.WriteAllText(Path.Combine(folder, "old.json"), $$"""{ "Benchmarks": [ {{_json("A", 1, 2, 3, 4, 5, 6)}} ] }""");
        File.WriteAllText(Path.Combine(folder, "new.json"), $$"""{ "Benchmarks": [ {{_json("A", 9, 2, 3, 4, 5, 6)}} ] }""");


        // Act
        var act = () => BenchmarkReportLoader.ReadBenchmarkReports(folder);


        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*old.json*Keep only one run of it.")
            .WithMessage("*new.json*");
        Directory.Delete(folder, true);
    }
}

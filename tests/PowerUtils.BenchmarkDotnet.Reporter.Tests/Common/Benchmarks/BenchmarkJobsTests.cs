using System.Collections.Generic;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Benchmarks;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Models;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Common.Benchmarks;

public sealed class BenchmarkJobsTests
{
    [Theory]
    [InlineData("T.M: Short(IterationCount=5)", "", "Short")]
    [InlineData("T.M: DefaultJob", "", "DefaultJob")]
    [InlineData("T.M: Job-ABC(Runtime=.NET 8.0) [N=1]", "N=1", "Job-ABC")]
    [InlineData("T.M: DefaultJob [N=1]", "N=1", "DefaultJob")]
    [InlineData("T.'a: b': Short(IterationCount=5)", "", "Short")]
    [InlineData("T.M: Short [x]", "", "Short [x]")]
    [InlineData("Short", "", "Short")]
    [InlineData(null, "", null)]
    public void When_A_Name_Is_Repeated_Should_Take_The_Job_From_The_DisplayInfo(string? displayInfo, string parameters, string? expected)
    {
        // Arrange
        var benchmarks = new List<BenchmarkReport>
        {
            new() { FullName = "N.T.M", DisplayInfo = displayInfo, Parameters = parameters },
            new() { FullName = "N.T.M", DisplayInfo = "T.M: Other" }
        };


        // Act
        BenchmarkJobs.IdentifyJobs(benchmarks);


        // Assert
        benchmarks[0].Job.Should().Be(expected);
        benchmarks[1].Job.Should().Be("Other");
    }

    [Fact]
    public void When_A_Name_Is_Repeated_In_One_List_Should_Name_The_Job_In_All_Of_Them()
    {
        // Arrange
        var first = new List<BenchmarkReport> { new() { FullName = "N.T.M", DisplayInfo = "T.M: A" }, new() { FullName = "N.T.Other", DisplayInfo = "T.Other: A" } };
        var second = new List<BenchmarkReport> { new() { FullName = "N.T.M", DisplayInfo = "T.M: A" }, new() { FullName = "N.T.M", DisplayInfo = "T.M: B" } };


        // Act
        BenchmarkJobs.IdentifyJobs(first, second);


        // Assert
        first[0].Job.Should().Be("A");
        first[1].Job.Should().BeNull();
        second[1].Job.Should().Be("B");
    }

    [Theory]
    [InlineData(null, "N.T.M")]
    [InlineData("Short", "N.T.M [Short]")]
    public void DisplayName_Should_Only_Include_An_Identified_Job(string? job, string expected)
    {
        // Arrange
        var benchmark = new BenchmarkReport { FullName = "N.T.M", Job = job };


        // Act
        var act = benchmark.DisplayName();


        // Assert
        act.Should().Be(expected);
    }
}

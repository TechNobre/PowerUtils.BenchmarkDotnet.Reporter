using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Exporters;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare.Models;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Commands.Compare.Exporters;

public sealed class ErrorColumnTests
{
    [Theory]
    [InlineData(2.0, 3.0, "2 ns", "3 ns")]
    [InlineData(2.0, null, "2 ns", "")]
    [InlineData(null, 3.0, "", "3 ns")]
    public void When_Any_Side_Has_The_Error_Should_Write_It_After_The_Mean(double? baseline, double? target, string expectedBaseline, string expectedTarget)
    {
        // Arrange
        var report = new ComparerReport();
        report.Comparisons.Add(new() { Type = "T", Name = "M", FullName = "N.T.M", Mean = MetricComparison.CalculateExecutionTime(10, 10, null, (decimal?)baseline, (decimal?)target) });
        report.Comparisons.Add(new() { Type = "T", Name = "Other", FullName = "N.T.Other", Mean = MetricComparison.CalculateExecutionTime(10, 10) });

        var written = string.Empty;
        var exporter = new MarkdownExporter((_, content) => written = content);


        // Act
        exporter.Generate(report, "output");


        // Assert
        var cells = written.Split('\n')
            .Where(line => line.Contains('|'))
            .Select(line => line.Split('|').Select(cell => cell.Trim()).ToList())
            .ToList();
        var column = cells[0].IndexOf("Error");
        column.Should().Be(cells[0].IndexOf("Mean") + 1);
        cells[2][column].Should().Be(expectedBaseline);
        cells[3][column].Should().Be(expectedTarget);
    }

    [Fact]
    public void When_No_Side_Has_The_Error_Should_Not_Write_The_Column()
    {
        // Arrange
        var report = new ComparerReport();
        report.Comparisons.Add(new() { Type = "T", Name = "M", FullName = "N.T.M", Mean = MetricComparison.CalculateExecutionTime(10, 10) });

        var written = string.Empty;
        var exporter = new MarkdownExporter((_, content) => written = content);


        // Act
        exporter.Generate(report, "output");


        // Assert
        written.Should().NotContain("Error");
    }
}

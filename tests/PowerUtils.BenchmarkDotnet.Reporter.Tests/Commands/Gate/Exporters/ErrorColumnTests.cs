using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Gate.Exporters;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Gate.Models;

namespace PowerUtils.BenchmarkDotnet.Reporter.Tests.Commands.Gate.Exporters;

public sealed class ErrorColumnTests
{
    private static GateReport.Result _result(decimal? error)
        => new() { Type = "T", Name = "M", FullName = "N.T.M", Mean = 10, MeanError = error };

    private static string _markdownOf(GateReport report)
    {
        var written = string.Empty;
        new MarkdownExporter((_, content) => written = content).Generate(report, "output");
        return written;
    }


    [Fact]
    public void When_Any_Result_Has_The_Error_Should_Write_It_After_The_Mean()
    {
        // Arrange
        var report = new GateReport { Results = [_result(2), _result(null)] };


        // Act
        var written = _markdownOf(report);


        // Assert
        var cells = written.Split('\n')
            .Where(line => line.Contains('|'))
            .Select(line => line.Split('|').Select(cell => cell.Trim()).ToList())
            .ToList();
        var column = cells[0].IndexOf("Error");
        column.Should().Be(cells[0].IndexOf("Mean") + 1);
        cells[2][column].Should().Be("2 ns");
        cells[3][column].Should().BeEmpty();
    }

    [Fact]
    public void When_No_Result_Has_The_Error_Should_Not_Write_The_Column()
    {
        // Arrange
        var report = new GateReport { Results = [_result(null)] };


        // Act
        var written = _markdownOf(report);


        // Assert
        written.Should().NotContain("Error");
    }
}

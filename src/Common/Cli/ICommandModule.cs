using System.CommandLine;

namespace PowerUtils.BenchmarkDotnet.Reporter.Common.Cli;

public interface ICommandModule
{
    Command Build();
}

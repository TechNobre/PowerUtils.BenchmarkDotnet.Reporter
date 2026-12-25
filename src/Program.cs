using System.CommandLine;
using System.Globalization;
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare;
using PowerUtils.BenchmarkDotnet.Reporter.Commands.Gate;
using PowerUtils.BenchmarkDotnet.Reporter.Common;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Cli;

// We print a lot of numbers here and we want to make it always in invariant way
Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;

var serviceCollection = new ServiceCollection();
serviceCollection
    .AddCompareCommand()
    .AddGateCommand()
    .AddCommon();

var rootCommand = new RootCommand(".NET BenchmarkDotNet Reporter Tool");

using var serviceProvider = serviceCollection.BuildServiceProvider();
foreach(var module in serviceProvider.GetServices<ICommandModule>())
{
    rootCommand.Subcommands.Add(module.Build());
}

// Without this, an unknown "-ft" is read as "-f t" and the error talks about an invalid format
var parserConfiguration = new ParserConfiguration { EnablePosixBundling = false };

return await rootCommand.Parse(args, parserConfiguration).InvokeAsync();

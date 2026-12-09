using Albion.Trader.Research;
using Albion.Trader.Research.Cli;
using Albion.Trader.Research.Nats;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

var services = new ResearchServices(
    Console.Out,
    Console.Error,
    TimeProvider.System,
    new NatsNetConnector(),
    DataDirectory.Resolve(
        Environment.GetEnvironmentVariable,
        OperatingSystem.IsWindows(),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));

return await ResearchCli.RunAsync(args, services, cancellation.Token).ConfigureAwait(false);

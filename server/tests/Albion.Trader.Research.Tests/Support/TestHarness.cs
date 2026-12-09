using Albion.Trader.Research.Cli;
using Microsoft.Extensions.Time.Testing;

namespace Albion.Trader.Research.Tests.Support;

/// <summary>Fake versions of everything a command touches: console, clock, NATS and the data directory.</summary>
internal sealed class TestHarness : IDisposable
{
    public static readonly DateTimeOffset Start = new(2026, 12, 9, 14, 0, 0, TimeSpan.Zero);

    public TestHarness() => Services = new ResearchServices(Out, Error, Time, Nats, Data.Path);

    public StringWriter Out { get; } = new();

    public StringWriter Error { get; } = new();

    public FakeTimeProvider Time { get; } = new(Start);

    public FakeNatsConnector Nats { get; } = new();

    public TempDirectory Data { get; } = new();

    public ResearchServices Services { get; }

    public Task<int> RunAsync(params string[] args) => ResearchCli.RunAsync(args, Services, TestContext.Current.CancellationToken);

    public void Dispose()
    {
        Out.Dispose();
        Error.Dispose();
        Data.Dispose();
    }
}

using Albion.Trader.Research.Cli;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.Cli;

public sealed class ResearchCliTests : IDisposable
{
    private readonly TestHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData("help")]
    [InlineData("--help")]
    [InlineData("-h")]
    public async Task Help_prints_the_usage(string flag)
    {
        (await _harness.RunAsync(flag)).ShouldBe(ResearchCli.Ok);

        _harness.Out.ToString().ShouldContain("nats-record");
        _harness.Out.ToString().ShouldContain("city-bonuses");
        _harness.Out.ToString().ShouldContain("game-constants");
    }

    [Fact]
    public async Task No_arguments_is_a_usage_error()
    {
        (await _harness.RunAsync()).ShouldBe(ResearchCli.UsageError);

        _harness.Error.ToString().ShouldContain("Missing command.");
        _harness.Error.ToString().ShouldContain("Commands:");
    }

    [Fact]
    public async Task An_unknown_command_is_a_usage_error()
    {
        (await _harness.RunAsync("frobnicate")).ShouldBe(ResearchCli.UsageError);

        _harness.Error.ToString().ShouldContain("Unknown command 'frobnicate'");
    }

    [Fact]
    public async Task Bad_input_data_is_reported_without_a_stack_trace()
    {
        var dump = _harness.Data.Write("dumps/abc/gamedata.xml", "<AO-GameData />");

        (await _harness.RunAsync("game-constants", "--dump", Path.GetDirectoryName(dump)!)).ShouldBe(ResearchCli.Failed);

        _harness.Error.ToString().ShouldStartWith("Error: gamedata.xml");
        _harness.Error.ToString().ShouldNotContain(" at ");
    }

    [Fact]
    public async Task Cancellation_by_the_user_returns_130()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        _harness.Nats.For("europe").StayOpen = true;

        var exit = await ResearchCli.RunAsync(["nats-record", "--out", _harness.Data.Path], _harness.Services, cancelled.Token);

        exit.ShouldBe(ResearchCli.Cancelled);
        _harness.Error.ToString().ShouldContain("Cancelled.");
    }
}

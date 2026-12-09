using System.Text.Json;
using Albion.Trader.Research.Cli;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.Nats;

public sealed class NatsRecordCommandTests : IDisposable
{
    private readonly TestHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task Records_every_server_and_topic_and_writes_a_manifest()
    {
        _harness.Nats.For("europe").Add("marketorders.deduped", "{\"Id\":1}").Add("goldprices.deduped", "{\"Prices\":[1]}");
        _harness.Nats.For("west").Add("marketorders.deduped", "{\"Id\":2}");
        var output = _harness.Data.Combine("capture");

        var exit = await _harness.RunAsync("nats-record", "--servers", "europe,west,EU", "--minutes", "0.5", "--out", output);

        exit.ShouldBe(ResearchCli.Ok);
        Directory.GetFiles(Path.Combine(output, "europe"), "*.ndjson").Length.ShouldBe(3);
        Directory.GetFiles(Path.Combine(output, "west"), "*.ndjson").Length.ShouldBe(3);
        _harness.Nats.For("europe").Disposed.ShouldBeTrue();

        using var manifest = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(output, "europe", "manifest.json"), TestContext.Current.CancellationToken));
        var root = manifest.RootElement;
        root.GetProperty("server").GetString().ShouldBe("europe");
        root.GetProperty("natsUrl").GetString().ShouldBe("nats://nats.albion-online-data.com:34222");
        root.GetProperty("natsUrl").GetString()!.ShouldNotContain("thenewalbiondata");
        root.GetProperty("requestedMinutes").GetDouble().ShouldBe(0.5);
        root.GetProperty("subjects").GetArrayLength().ShouldBe(3);
        root.GetProperty("subjects")[0].GetProperty("messages").GetInt64().ShouldBe(1);

        var stdout = _harness.Out.ToString();
        stdout.ShouldContain("Recording marketorders.deduped, markethistories.deduped, goldprices.deduped from europe, west for 0.5 min");
        stdout.ShouldContain("[europe] marketorders.deduped: 1 messages, 8 bytes, 0 non-JSON");
    }

    [Fact]
    public async Task Defaults_to_europe_and_a_timestamped_folder_under_the_data_directory()
    {
        _harness.Nats.For("europe").Add("markethistories.deduped", "{\"AlbionId\":4974}");

        (await _harness.RunAsync("nats-record", "--topics", "markethistories.deduped")).ShouldBe(ResearchCli.Ok);

        var folder = _harness.Data.Combine("fixtures", "20261209-140000", "europe");
        File.Exists(Path.Combine(folder, "markethistories.deduped.ndjson")).ShouldBeTrue();
        File.Exists(Path.Combine(folder, "manifest.json")).ShouldBeTrue();
    }

    [Fact]
    public async Task Stops_when_the_requested_duration_has_passed()
    {
        var europe = _harness.Nats.For("europe");
        europe.StayOpen = true;
        europe.Add("marketorders.deduped", "{\"Id\":1}");

        var run = _harness.RunAsync("nats-record", "--topics", "marketorders.deduped", "--minutes", "10", "--out", _harness.Data.Path);
        await europe.Drained.Task.WaitAsync(TestContext.Current.CancellationToken);
        run.IsCompleted.ShouldBeFalse();

        _harness.Time.Advance(TimeSpan.FromMinutes(10));

        (await run.WaitAsync(TestContext.Current.CancellationToken)).ShouldBe(ResearchCli.Ok);
        _harness.Out.ToString().ShouldContain("[europe] marketorders.deduped: 1 messages");
    }

    [Fact]
    public async Task A_server_that_cannot_connect_fails_the_run_but_not_the_others()
    {
        _harness.Nats.Failing.Add("east");
        _harness.Nats.For("west").Add("marketorders.deduped", "{\"Id\":2}");

        var exit = await _harness.RunAsync("nats-record", "--servers", "west,east", "--out", _harness.Data.Path);

        exit.ShouldBe(ResearchCli.Failed);
        _harness.Error.ToString().ShouldContain("[east] recording failed: east: connection refused");
        File.Exists(_harness.Data.Combine("west", "manifest.json")).ShouldBeTrue();
        File.Exists(_harness.Data.Combine("east", "manifest.json")).ShouldBeFalse();
    }

    [Fact]
    public async Task A_cancellation_the_user_did_not_ask_for_is_reported_as_a_failed_server()
    {
        var europe = _harness.Nats.For("europe").Add("marketorders.deduped", "{\"Id\":1}");
        europe.FailWith = new OperationCanceledException("The NATS client gave up.");

        var exit = await _harness.RunAsync("nats-record", "--topics", "marketorders.deduped", "--out", _harness.Data.Path);

        exit.ShouldBe(ResearchCli.Failed);
        _harness.Error.ToString().ShouldContain("[europe] recording failed: The NATS client gave up.");
        europe.Disposed.ShouldBeTrue();
    }

    [Fact]
    public async Task Running_out_of_time_while_connecting_fails_that_server_cleanly()
    {
        _harness.Nats.Hanging.Add("europe");

        var run = _harness.RunAsync("nats-record", "--minutes", "1", "--out", _harness.Data.Path);
        await _harness.Nats.ConnectStarted.Task.WaitAsync(TestContext.Current.CancellationToken);
        _harness.Time.Advance(TimeSpan.FromMinutes(1));

        (await run.WaitAsync(TestContext.Current.CancellationToken)).ShouldBe(ResearchCli.Failed);
        _harness.Error.ToString().ShouldContain("[europe] stopped before the connection was established.");
    }

    [Theory]
    [InlineData("--servers", "mars")]
    [InlineData("--minutes", "0")]
    [InlineData("--duration", "5")]
    public async Task Bad_options_are_usage_errors(string option, string value) =>
        (await _harness.RunAsync("nats-record", option, value)).ShouldBe(ResearchCli.UsageError);
}

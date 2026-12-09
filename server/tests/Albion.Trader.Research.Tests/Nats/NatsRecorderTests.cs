using System.Buffers;
using System.Text;
using System.Text.Json;
using Albion.Trader.Research.Nats;
using Albion.Trader.Research.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace Albion.Trader.Research.Tests.Nats;

public sealed class NatsRecorderTests : IDisposable
{
    private const string Orders = "marketorders.deduped";
    private const string Gold = "goldprices.deduped";
    private static readonly DateTimeOffset ReceivedAt = new(2026, 12, 9, 14, 28, 27, 679, TimeSpan.Zero);

    private readonly TempDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    [Theory]
    [InlineData("{\"a\":1}", true)]
    [InlineData("[1,2,3]", true)]
    [InlineData("42", true)]
    [InlineData("\"text\"", true)]
    [InlineData("  {\"a\":1}  ", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("{\"a\":1", false)]
    [InlineData("{\"a\":1} {\"b\":2}", false)]
    [InlineData("not json", false)]
    public void IsSingleJsonValue_accepts_exactly_one_complete_value(string payload, bool expected) =>
        NatsRecorder.IsSingleJsonValue(Encoding.UTF8.GetBytes(payload)).ShouldBe(expected);

    [Fact]
    public void WriteEnvelope_embeds_a_json_payload_verbatim()
    {
        var line = Envelope("{\"Id\":15618934055,\"UnitPriceSilver\":15021}", out var isJson);

        isJson.ShouldBeTrue();
        line.ShouldBe("{\"receivedAt\":\"2026-12-09T14:28:27.679Z\",\"subject\":\"marketorders.deduped\",\"payload\":{\"Id\":15618934055,\"UnitPriceSilver\":15021}}");
    }

    [Fact]
    public void WriteEnvelope_keeps_a_multi_line_payload_on_one_line()
    {
        var line = Envelope("{\n  \"Id\": 1,\r\n  \"Name\": \"a\\nb\"\n}", out var isJson);

        isJson.ShouldBeTrue();
        line.ShouldNotContain('\n');
        line.ShouldNotContain('\r');
        using var document = JsonDocument.Parse(line);
        document.RootElement.GetProperty("payload").GetProperty("Name").GetString().ShouldBe("a\nb");
    }

    [Fact]
    public void WriteEnvelope_stores_a_non_json_payload_as_base64()
    {
        var line = Envelope("\u0001binary", out var isJson);

        isJson.ShouldBeFalse();
        using var document = JsonDocument.Parse(line);
        document.RootElement.TryGetProperty("payload", out _).ShouldBeFalse();
        Encoding.UTF8.GetString(document.RootElement.GetProperty("payloadBase64").GetBytesFromBase64()).ShouldBe("\u0001binary");
    }

    [Fact]
    public async Task RecordAsync_writes_one_ndjson_file_per_subject_and_counts_what_it_saw()
    {
        var subscriber = new FakeNatsSubscriber()
            .Add(Orders, "{\"Id\":1}")
            .Add(Orders, "{\"Id\":2}")
            .Add(Orders, "oops");
        var time = new FakeTimeProvider(ReceivedAt);

        var recordings = await new NatsRecorder(time).RecordAsync(subscriber, [Orders, Gold], _directory.Path, TestContext.Current.CancellationToken);

        var orders = recordings.Single(r => r.Subject == Orders);
        orders.File.ShouldBe("marketorders.deduped.ndjson");
        orders.Messages.ShouldBe(3);
        orders.PayloadBytes.ShouldBe(20);
        orders.NonJsonPayloads.ShouldBe(1);
        orders.FirstReceivedAt.ShouldBe(ReceivedAt);
        orders.LastReceivedAt.ShouldBe(ReceivedAt);

        var gold = recordings.Single(r => r.Subject == Gold);
        gold.Messages.ShouldBe(0);
        gold.FirstReceivedAt.ShouldBeNull();

        var lines = await File.ReadAllLinesAsync(_directory.Combine(orders.File), TestContext.Current.CancellationToken);
        lines.Length.ShouldBe(3);
        lines[0].ShouldContain("\"payload\":{\"Id\":1}");
        lines[2].ShouldContain("\"payloadBase64\"");
        (await File.ReadAllTextAsync(_directory.Combine(gold.File), TestContext.Current.CancellationToken)).ShouldBeEmpty();
    }

    [Fact]
    public async Task RecordAsync_treats_cancellation_as_the_normal_end_of_a_live_stream()
    {
        var subscriber = new FakeNatsSubscriber { StayOpen = true }.Add(Orders, "{\"Id\":1}");
        using var stop = new CancellationTokenSource();
        var recording = new NatsRecorder(TimeProvider.System).RecordAsync(subscriber, [Orders], _directory.Path, stop.Token);

        await subscriber.Drained.Task.WaitAsync(TestContext.Current.CancellationToken);
        await stop.CancelAsync();
        var recordings = await recording;

        recordings.Single().Messages.ShouldBe(1);
        (await File.ReadAllLinesAsync(_directory.Combine(recordings.Single().File), TestContext.Current.CancellationToken)).Length.ShouldBe(1);
    }

    [Fact]
    public async Task RecordAsync_passes_on_a_stream_failure_after_keeping_what_arrived()
    {
        var subscriber = new FakeNatsSubscriber { FailWith = new IOException("connection reset") }.Add(Orders, "{\"Id\":1}");

        var failure = await Should.ThrowAsync<IOException>(() =>
            new NatsRecorder(TimeProvider.System).RecordAsync(subscriber, [Orders], _directory.Path, TestContext.Current.CancellationToken));

        failure.Message.ShouldBe("connection reset");
        (await File.ReadAllLinesAsync(_directory.Combine(NatsRecorder.FileNameFor(Orders)), TestContext.Current.CancellationToken))
            .ShouldHaveSingleItem().ShouldContain("\"payload\":{\"Id\":1}");
    }

    private static string Envelope(string payload, out bool isJson)
    {
        var buffer = new ArrayBufferWriter<byte>();
        isJson = NatsRecorder.WriteEnvelope(buffer, new NatsPayload(Orders, Encoding.UTF8.GetBytes(payload)), ReceivedAt);
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}

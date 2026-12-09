using System.Globalization;
using System.Text.Json;
using Albion.Trader.Research.Aodp;
using Albion.Trader.Research.Cli;

namespace Albion.Trader.Research.Nats;

/// <summary>
/// <c>nats-record</c>: records the deduped AODP topics of one or more servers for a fixed time
/// (HANDOFF.md 13, Phase 0: at least 10 minutes of each topic). Layout:
/// <c>&lt;out&gt;/&lt;server&gt;/&lt;topic&gt;.ndjson</c> plus <c>manifest.json</c> per server.
/// </summary>
internal static class NatsRecordCommand
{
    public const string Name = "nats-record";

    public static readonly IReadOnlyList<string> DefaultTopics =
    [
        "marketorders.deduped",
        "markethistories.deduped",
        "goldprices.deduped",
    ];

    public const string Usage =
        "nats-record [--servers europe,west,east] [--topics t1,t2] [--minutes 12] [--out <dir>]";

    public static async Task<int> RunAsync(CommandLine command, ResearchServices services, CancellationToken cancellationToken)
    {
        command.EnsureOnly("servers", "topics", "minutes", "out");
        var servers = command.GetList("servers", ["europe"]).Select(AodpServer.Parse).Distinct().ToArray();
        var topics = command.GetList("topics", DefaultTopics).Distinct(StringComparer.Ordinal).ToArray();
        var minutes = command.GetPositiveDouble("minutes", 12);
        var startedAt = services.Time.GetUtcNow();
        var output = command.GetString("out")
            ?? Path.Combine(services.DataDirectory, "fixtures", startedAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));

        await services.Out.WriteLineAsync(
            $"Recording {string.Join(", ", topics)} from {string.Join(", ", servers.Select(s => s.Name))} " +
            $"for {minutes.ToString(CultureInfo.InvariantCulture)} min into {output}").ConfigureAwait(false);

        using var timer = new CancellationTokenSource(TimeSpan.FromMinutes(minutes), services.Time);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timer.Token);

        var results = await Task.WhenAll(servers.Select(server =>
            RecordServerAsync(server, topics, Path.Combine(output, server.Name), minutes, services, linked.Token))).ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();
        return results.All(ok => ok) ? 0 : 1;
    }

    private static async Task<bool> RecordServerAsync(
        AodpServer server,
        IReadOnlyList<string> topics,
        string directory,
        double minutes,
        ResearchServices services,
        CancellationToken cancellationToken)
    {
        var startedAt = services.Time.GetUtcNow();
        IReadOnlyList<SubjectRecording> recordings;
        try
        {
            var subscriber = await services.Nats.ConnectAsync(server, cancellationToken).ConfigureAwait(false);
            await using (subscriber.ConfigureAwait(false))
            {
                recordings = await new NatsRecorder(services.Time)
                    .RecordAsync(subscriber, topics, directory, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The recorder ends normally on cancellation, so this can only be the connection attempt:
            // the time ran out (or the user stopped) before the server answered. Nothing was recorded.
            await services.Error.WriteLineAsync($"[{server.Name}] stopped before the connection was established.").ConfigureAwait(false);
            return false;
        }
        catch (Exception ex)
        {
            // One server failing (refused, dropped, or cancelled by the client library itself) must not
            // lose the other servers' recordings; the run's exit code reports it.
            await services.Error.WriteLineAsync($"[{server.Name}] recording failed: {ex.Message}").ConfigureAwait(false);
            return false;
        }

        var manifest = new RecordingManifest(
            server.Name,
            server.NatsUrl,
            startedAt,
            services.Time.GetUtcNow(),
            minutes,
            recordings,
            $"Albion.Trader.Research {typeof(NatsRecordCommand).Assembly.GetName().Version}");
        await File.WriteAllTextAsync(
            Path.Combine(directory, "manifest.json"),
            JsonSerializer.Serialize(manifest, ResearchJsonContext.Default.RecordingManifest),
            CancellationToken.None).ConfigureAwait(false);

        foreach (var recording in recordings)
        {
            await services.Out.WriteLineAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"[{server.Name}] {recording.Subject}: {recording.Messages:N0} messages, {recording.PayloadBytes:N0} bytes, {recording.NonJsonPayloads} non-JSON")).ConfigureAwait(false);
        }

        return true;
    }
}

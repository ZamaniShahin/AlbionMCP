using System.Buffers;
using System.Text.Json;

namespace Albion.Trader.Research.Nats;

/// <summary>What was recorded for one subject.</summary>
internal sealed record SubjectRecording(
    string Subject,
    string File,
    long Messages,
    long PayloadBytes,
    long NonJsonPayloads,
    DateTimeOffset? FirstReceivedAt,
    DateTimeOffset? LastReceivedAt);

/// <summary>
/// Records raw NATS messages into one NDJSON file per subject. Each line is an envelope
/// <c>{"receivedAt":…,"subject":…,"payload":&lt;the message JSON, verbatim&gt;}</c>; a payload that is
/// not valid JSON is kept as <c>"payloadBase64"</c> instead, so nothing is ever lost or reformatted.
/// Recording stops when the token is cancelled (the normal way to end a timed recording) or the
/// subscription ends.
/// </summary>
internal sealed class NatsRecorder(TimeProvider time)
{
    private static readonly byte[] NewLine = "\n"u8.ToArray();

    public static string FileNameFor(string subject) => subject + ".ndjson";

    public async Task<IReadOnlyList<SubjectRecording>> RecordAsync(
        INatsSubscriber subscriber,
        IReadOnlyList<string> subjects,
        string directory,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);
        var recordings = subjects
            .Select(subject => RecordSubjectAsync(subscriber, subject, directory, cancellationToken))
            .ToArray();
        return await Task.WhenAll(recordings).ConfigureAwait(false);
    }

    private async Task<SubjectRecording> RecordSubjectAsync(
        INatsSubscriber subscriber,
        string subject,
        string directory,
        CancellationToken cancellationToken)
    {
        var fileName = FileNameFor(subject);
        long messages = 0, payloadBytes = 0, nonJson = 0;
        DateTimeOffset? first = null, last = null;
        var buffer = new ArrayBufferWriter<byte>(4096);

        var stream = new FileStream(
            Path.Combine(directory, fileName),
            FileMode.Create,
            FileAccess.Write,
            FileShare.Read,
            bufferSize: 64 * 1024,
            useAsync: true);
        await using (stream.ConfigureAwait(false))
        {
            try
            {
                await foreach (var message in subscriber
                    .SubscribeAsync(subject, cancellationToken)
                    .WithCancellation(cancellationToken)
                    .ConfigureAwait(false))
                {
                    var receivedAt = time.GetUtcNow();
                    first ??= receivedAt;
                    last = receivedAt;
                    messages++;
                    payloadBytes += message.Data.Length;

                    buffer.ResetWrittenCount();
                    if (!WriteEnvelope(buffer, message, receivedAt))
                    {
                        nonJson++;
                    }

                    await stream.WriteAsync(buffer.WrittenMemory, CancellationToken.None).ConfigureAwait(false);
                    await stream.WriteAsync(NewLine, CancellationToken.None).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // A timed recording ends by cancellation; what was received so far is the result.
            }

            await stream.FlushAsync(CancellationToken.None).ConfigureAwait(false);
        }

        return new SubjectRecording(subject, fileName, messages, payloadBytes, nonJson, first, last);
    }

    /// <summary>Writes one envelope; returns false when the payload was not JSON and was stored as base64.</summary>
    internal static bool WriteEnvelope(IBufferWriter<byte> output, NatsPayload message, DateTimeOffset receivedAt)
    {
        using var writer = new Utf8JsonWriter(output);
        writer.WriteStartObject();
        writer.WriteString("receivedAt", receivedAt.UtcDateTime);
        writer.WriteString("subject", message.Subject);

        var isJson = IsSingleJsonValue(message.Data.Span);
        if (isJson && message.Data.Span.IndexOfAny((byte)'\n', (byte)'\r') < 0)
        {
            writer.WritePropertyName("payload");
            writer.WriteRawValue(message.Data.Span, skipInputValidation: true);
        }
        else if (isJson)
        {
            // Line breaks between tokens would split the NDJSON line; only whitespace is normalised.
            using var document = JsonDocument.Parse(message.Data);
            writer.WritePropertyName("payload");
            document.WriteTo(writer);
        }
        else
        {
            writer.WriteBase64String("payloadBase64", message.Data.Span);
        }

        writer.WriteEndObject();
        writer.Flush();
        return isJson;
    }

    /// <summary>True when <paramref name="data"/> is exactly one complete JSON value.</summary>
    internal static bool IsSingleJsonValue(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty)
        {
            return false;
        }

        try
        {
            // With a final block every malformed case throws: no token, an unfinished value, or (because
            // multiple values are not allowed) anything after the value. Reaching the end returns false.
            var reader = new Utf8JsonReader(data, isFinalBlock: true, state: default);
            reader.Read();
            reader.Skip();
            return !reader.Read();
        }
        catch (JsonException)
        {
            return false;
        }
    }
}

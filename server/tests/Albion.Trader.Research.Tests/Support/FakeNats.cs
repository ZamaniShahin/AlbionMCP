using System.Runtime.CompilerServices;
using System.Text;
using Albion.Trader.Research.Aodp;
using Albion.Trader.Research.Nats;

namespace Albion.Trader.Research.Tests.Support;

/// <summary>Hands out one <see cref="FakeNatsSubscriber"/> per server; servers listed in <see cref="Failing"/> refuse to connect.</summary>
internal sealed class FakeNatsConnector : INatsConnector
{
    private readonly Dictionary<string, FakeNatsSubscriber> _subscribers = new(StringComparer.Ordinal);

    public HashSet<string> Failing { get; } = new(StringComparer.Ordinal);

    /// <summary>Servers whose connection attempt never completes until it is cancelled.</summary>
    public HashSet<string> Hanging { get; } = new(StringComparer.Ordinal);

    public TaskCompletionSource ConnectStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public FakeNatsSubscriber For(string server)
    {
        if (!_subscribers.TryGetValue(server, out var subscriber))
        {
            subscriber = new FakeNatsSubscriber();
            _subscribers[server] = subscriber;
        }

        return subscriber;
    }

    public async Task<INatsSubscriber> ConnectAsync(AodpServer server, CancellationToken cancellationToken)
    {
        ConnectStarted.TrySetResult();
        if (Hanging.Contains(server.Name))
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        return Failing.Contains(server.Name)
            ? throw new IOException($"{server.Name}: connection refused")
            : For(server.Name);
    }
}

/// <summary>
/// Replays queued payloads per subject. With <see cref="StayOpen"/> the stream then waits for cancellation,
/// like a live subscription; otherwise it ends.
/// </summary>
internal sealed class FakeNatsSubscriber : INatsSubscriber
{
    private readonly Dictionary<string, List<byte[]>> _messages = new(StringComparer.Ordinal);

    public bool StayOpen { get; set; }

    /// <summary>Thrown after the queued payloads, like a connection that drops mid-stream.</summary>
    public Exception? FailWith { get; set; }

    public bool Disposed { get; private set; }

    public TaskCompletionSource Subscribed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Set when a <see cref="StayOpen"/> stream has handed out every queued payload and the consumer has come
    /// back for more, i.e. everything queued has been processed. Tests wait for it before stopping a recording.
    /// </summary>
    public TaskCompletionSource Drained { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public FakeNatsSubscriber Add(string subject, string payload) => Add(subject, Encoding.UTF8.GetBytes(payload));

    public FakeNatsSubscriber Add(string subject, byte[] payload)
    {
        if (!_messages.TryGetValue(subject, out var list))
        {
            list = [];
            _messages[subject] = list;
        }

        list.Add(payload);
        return this;
    }

    public async IAsyncEnumerable<NatsPayload> SubscribeAsync(string subject, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Subscribed.TrySetResult();
        foreach (var payload in _messages.GetValueOrDefault(subject) ?? [])
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return new NatsPayload(subject, payload);
        }

        if (FailWith is not null)
        {
            throw FailWith;
        }

        if (StayOpen)
        {
            Drained.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}

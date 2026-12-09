using Albion.Trader.Research.Aodp;

namespace Albion.Trader.Research.Nats;

/// <summary>One message as it arrived: the subject and the raw payload bytes, undecoded.</summary>
internal sealed record NatsPayload(string Subject, ReadOnlyMemory<byte> Data);

/// <summary>An open connection that can stream raw messages for a subject.</summary>
internal interface INatsSubscriber : IAsyncDisposable
{
    IAsyncEnumerable<NatsPayload> SubscribeAsync(string subject, CancellationToken cancellationToken);
}

/// <summary>Opens <see cref="INatsSubscriber"/> connections to an AODP region.</summary>
internal interface INatsConnector
{
    Task<INatsSubscriber> ConnectAsync(AodpServer server, CancellationToken cancellationToken);
}

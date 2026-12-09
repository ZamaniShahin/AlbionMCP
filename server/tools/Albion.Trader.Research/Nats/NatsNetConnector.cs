using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Albion.Trader.Research.Aodp;
using NATS.Client.Core;

namespace Albion.Trader.Research.Nats;

/// <summary>
/// The real NATS connection (NATS.Net). It is a thin adapter over the network, so it is covered by the
/// live recording and the opt-in live test rather than by unit tests.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Network adapter; exercised by live recordings and the opt-in live test.")]
internal sealed class NatsNetConnector : INatsConnector
{
    public async Task<INatsSubscriber> ConnectAsync(AodpServer server, CancellationToken cancellationToken)
    {
        var options = NatsOpts.Default with
        {
            Url = server.NatsUrl,
            Name = "albion-trader-research",
            AuthOpts = NatsAuthOpts.Default with { Username = AodpServer.NatsUser, Password = AodpServer.NatsPassword },
        };

        var connection = new NatsConnection(options);
        try
        {
            await connection.ConnectAsync().ConfigureAwait(false);
            return new Subscriber(connection);
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private sealed class Subscriber(NatsConnection connection) : INatsSubscriber
    {
        public async IAsyncEnumerable<NatsPayload> SubscribeAsync(
            string subject,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var message in connection
                .SubscribeAsync<byte[]>(subject, cancellationToken: cancellationToken)
                .ConfigureAwait(false))
            {
                yield return new NatsPayload(message.Subject, message.Data ?? []);
            }
        }

        public ValueTask DisposeAsync() => connection.DisposeAsync();
    }
}

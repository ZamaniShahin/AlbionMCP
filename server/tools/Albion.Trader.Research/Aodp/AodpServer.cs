using System.Globalization;
using Albion.Trader.Research.Cli;

namespace Albion.Trader.Research.Aodp;

/// <summary>
/// One Albion Online Data Project region: its REST host and its NATS port (HANDOFF.md 5.1 and 5.2).
/// The NATS credentials are public and documented by the project.
/// </summary>
internal sealed record AodpServer(string Name, string RestHost, int NatsPort)
{
    public const string NatsHost = "nats.albion-online-data.com";
    public const string NatsUser = "public";
    public const string NatsPassword = "thenewalbiondata";

    public static readonly AodpServer West = new("west", "west.albion-online-data.com", 4222);
    public static readonly AodpServer East = new("east", "east.albion-online-data.com", 24222);
    public static readonly AodpServer Europe = new("europe", "europe.albion-online-data.com", 34222);

    private static readonly Dictionary<string, AodpServer> ByAlias = new(StringComparer.OrdinalIgnoreCase)
    {
        ["west"] = West,
        ["americas"] = West,
        ["east"] = East,
        ["asia"] = East,
        ["europe"] = Europe,
        ["eu"] = Europe,
    };

    public static IReadOnlyList<AodpServer> All { get; } = [West, East, Europe];

    /// <summary>The NATS URL without credentials (they are passed separately so they never end up in logs).</summary>
    public string NatsUrl => $"nats://{NatsHost}:{NatsPort.ToString(CultureInfo.InvariantCulture)}";

    public Uri RestBaseUri => new($"https://{RestHost}/", UriKind.Absolute);

    public static AodpServer Parse(string value) =>
        ByAlias.TryGetValue(value.Trim(), out var server)
            ? server
            : throw new CliUsageException($"Unknown server '{value}'. Use europe, west or east.");
}

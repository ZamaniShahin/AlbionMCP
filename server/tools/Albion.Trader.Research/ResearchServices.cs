using Albion.Trader.Research.Nats;

namespace Albion.Trader.Research;

/// <summary>Everything a command touches outside its own logic, so tests can substitute each piece.</summary>
internal sealed record ResearchServices(
    TextWriter Out,
    TextWriter Error,
    TimeProvider Time,
    INatsConnector Nats,
    string DataDirectory);

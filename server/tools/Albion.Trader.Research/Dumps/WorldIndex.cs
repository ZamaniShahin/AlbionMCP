using System.Text.Json;

namespace Albion.Trader.Research.Dumps;

/// <summary>
/// <c>formatted/world.json</c>: cluster index → unique name. Cities are zones (Thetford is <c>0000</c>);
/// their marketplaces are separate locations named "&lt;city&gt; Market" (Thetford Market is <c>0007</c>),
/// and those market ids are what AODP reports as <c>LocationId</c>.
/// </summary>
internal sealed class WorldIndex
{
    private readonly Dictionary<string, string> _nameByIndex;
    private readonly Dictionary<string, string> _indexByName;

    private WorldIndex(Dictionary<string, string> nameByIndex, Dictionary<string, string> indexByName)
    {
        _nameByIndex = nameByIndex;
        _indexByName = indexByName;
    }

    public static WorldIndex Read(Stream json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("world.json must be a JSON array.");
        }

        var nameByIndex = new Dictionary<string, string>(StringComparer.Ordinal);
        var indexByName = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in document.RootElement.EnumerateArray())
        {
            var index = RequiredString(entry, "Index");
            var name = RequiredString(entry, "UniqueName");
            nameByIndex.TryAdd(index, name);
            indexByName.TryAdd(name, index);
        }

        return new WorldIndex(nameByIndex, indexByName);
    }

    public string? NameOf(string clusterIndex) => _nameByIndex.GetValueOrDefault(clusterIndex);

    /// <summary>The marketplace location of a zone, e.g. "Lymhurst" → "1002" (from "Lymhurst Market").</summary>
    public string? MarketOf(string zoneName) => _indexByName.GetValueOrDefault(zoneName + " Market");

    private static string RequiredString(JsonElement entry, string property) =>
        entry.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : throw new InvalidDataException($"world.json entry is missing the string property '{property}'.");
}

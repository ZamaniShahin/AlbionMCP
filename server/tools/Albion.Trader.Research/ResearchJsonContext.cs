using System.Text.Json.Serialization;
using Albion.Trader.Research.Nats;

namespace Albion.Trader.Research;

/// <summary>Source-generated JSON metadata (no reflection serialization; HANDOFF.md 6.3).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(RecordingManifest))]
internal sealed partial class ResearchJsonContext : JsonSerializerContext;

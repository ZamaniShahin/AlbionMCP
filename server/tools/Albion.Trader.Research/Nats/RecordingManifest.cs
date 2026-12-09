namespace Albion.Trader.Research.Nats;

/// <summary>Written next to the NDJSON files of one server so a recording documents itself.</summary>
internal sealed record RecordingManifest(
    string Server,
    string NatsUrl,
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    double RequestedMinutes,
    IReadOnlyList<SubjectRecording> Subjects,
    string Tool);

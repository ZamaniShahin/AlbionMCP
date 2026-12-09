using System.Text.Json;
using Albion.Trader.Research.Cli;

namespace Albion.Trader.Research.Dumps;

/// <summary>
/// A downloaded dump: <c>&lt;data dir&gt;/dumps/&lt;sha&gt;/</c> as written by <c>scripts/fetch-dumps.ps1</c>, whose
/// <c>manifest.json</c> records the commit. Without an explicit directory the newest download is used.
/// </summary>
internal sealed record DumpSource(string Directory, string Sha, string? CommittedAt)
{
    public static DumpSource Resolve(string? explicitDirectory, string dataDirectory)
    {
        var directory = explicitDirectory ?? Latest(Path.Combine(dataDirectory, "dumps"));
        if (!System.IO.Directory.Exists(directory))
        {
            throw new CliUsageException($"Dump directory '{directory}' does not exist. Run scripts/fetch-dumps.ps1 first.");
        }

        // fetch-dumps.ps1 names the folder after the commit, so the folder name is the fallback sha.
        var folderName = Path.GetFileName(Path.TrimEndingDirectorySeparator(directory));
        var manifestPath = Path.Combine(directory, "manifest.json");
        if (!File.Exists(manifestPath))
        {
            return new DumpSource(directory, folderName, null);
        }

        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = manifest.RootElement;
        var sha = root.TryGetProperty("sha", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString()! : folderName;
        var committedAt = root.TryGetProperty("committedAt", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null;
        return new DumpSource(directory, sha, committedAt);
    }

    public TextReader OpenText(string relativePath)
    {
        var path = Path.Combine(Directory, relativePath);
        return File.Exists(path)
            ? new StreamReader(path)
            : throw new CliUsageException($"The dump at '{Directory}' has no '{relativePath}'. Re-run scripts/fetch-dumps.ps1 (with -IncludeLocalization for localization.xml).");
    }

    public Stream OpenRead(string relativePath)
    {
        var path = Path.Combine(Directory, relativePath);
        return File.Exists(path)
            ? File.OpenRead(path)
            : throw new CliUsageException($"The dump at '{Directory}' has no '{relativePath}'. Re-run scripts/fetch-dumps.ps1.");
    }

    private static string Latest(string dumpsDirectory)
    {
        var newest = System.IO.Directory.Exists(dumpsDirectory)
            ? new DirectoryInfo(dumpsDirectory).EnumerateDirectories().MaxBy(d => d.LastWriteTimeUtc)
            : null;
        return newest?.FullName
            ?? throw new CliUsageException($"No dumps found under '{dumpsDirectory}'. Run scripts/fetch-dumps.ps1 or pass --dump.");
    }
}

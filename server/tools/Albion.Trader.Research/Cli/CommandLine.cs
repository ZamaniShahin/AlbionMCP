using System.Globalization;

namespace Albion.Trader.Research.Cli;

/// <summary>
/// A parsed command line: a command name followed by <c>--name value</c> options and
/// <c>--flag</c> switches. Option names are case-insensitive; every option may appear once.
/// </summary>
internal sealed class CommandLine
{
    private const string Prefix = "--";
    private readonly Dictionary<string, string?> _options;

    private CommandLine(string command, Dictionary<string, string?> options)
    {
        Command = command;
        _options = options;
    }

    public string Command { get; }

    public static CommandLine Parse(IReadOnlyList<string> args)
    {
        if (args.Count == 0 || args[0].StartsWith(Prefix, StringComparison.Ordinal))
        {
            throw new CliUsageException("Missing command.");
        }

        var options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; i < args.Count; i++)
        {
            var token = args[i];
            if (!token.StartsWith(Prefix, StringComparison.Ordinal) || token.Length == Prefix.Length)
            {
                throw new CliUsageException($"Unexpected argument '{token}'.");
            }

            var name = token[Prefix.Length..];
            string? value = null;
            if (i + 1 < args.Count && !args[i + 1].StartsWith(Prefix, StringComparison.Ordinal))
            {
                value = args[++i];
            }

            if (!options.TryAdd(name, value))
            {
                throw new CliUsageException($"Option '--{name}' was given more than once.");
            }
        }

        return new CommandLine(args[0], options);
    }

    /// <summary>Rejects options the command does not know, so a typo never silently falls back to a default.</summary>
    public void EnsureOnly(params string[] known)
    {
        foreach (var name in _options.Keys)
        {
            if (!known.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                throw new CliUsageException($"Unknown option '--{name}' for '{Command}'.");
            }
        }
    }

    public bool HasFlag(string name)
    {
        if (!_options.TryGetValue(name, out var value))
        {
            return false;
        }

        return value is null ? true : throw new CliUsageException($"Option '--{name}' does not take a value.");
    }

    public string? GetString(string name)
    {
        if (!_options.TryGetValue(name, out var value))
        {
            return null;
        }

        return value ?? throw new CliUsageException($"Option '--{name}' needs a value.");
    }

    public string GetRequiredString(string name) =>
        GetString(name) ?? throw new CliUsageException($"Missing required option '--{name}'.");

    public int GetPositiveInt(string name, int defaultValue)
    {
        var text = GetString(name);
        if (text is null)
        {
            return defaultValue;
        }

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value > 0
            ? value
            : throw new CliUsageException($"Option '--{name}' must be a positive whole number, not '{text}'.");
    }

    public double GetPositiveDouble(string name, double defaultValue)
    {
        var text = GetString(name);
        if (text is null)
        {
            return defaultValue;
        }

        return double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) && value > 0
            ? value
            : throw new CliUsageException($"Option '--{name}' must be a positive number, not '{text}'.");
    }

    /// <summary>A comma-separated list; empty entries are dropped. Returns <paramref name="defaultValue"/> when absent.</summary>
    public IReadOnlyList<string> GetList(string name, IReadOnlyList<string> defaultValue)
    {
        var text = GetString(name);
        if (text is null)
        {
            return defaultValue;
        }

        var items = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return items.Length > 0 ? items : throw new CliUsageException($"Option '--{name}' needs at least one value.");
    }
}

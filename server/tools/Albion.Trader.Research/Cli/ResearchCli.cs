using Albion.Trader.Research.Dumps;
using Albion.Trader.Research.Nats;

namespace Albion.Trader.Research.Cli;

/// <summary>Entry point of the research tool: parses the command line and dispatches to a command.</summary>
internal static class ResearchCli
{
    public const int Ok = 0;
    public const int Failed = 1;
    public const int UsageError = 2;
    public const int Cancelled = 130;

    public static string Usage { get; } = string.Join(
        Environment.NewLine,
        "Albion Trader research tool (Phase 0). Commands:",
        "  " + NatsRecordCommand.Usage,
        "  " + DumpCommands.CityBonusesUsage,
        "  " + DumpCommands.GameConstantsUsage,
        "  help");

    public static async Task<int> RunAsync(IReadOnlyList<string> args, ResearchServices services, CancellationToken cancellationToken)
    {
        if (args.Count > 0 && args[0] is "help" or "--help" or "-h")
        {
            await services.Out.WriteLineAsync(Usage).ConfigureAwait(false);
            return Ok;
        }

        try
        {
            var command = CommandLine.Parse(args);
            return command.Command switch
            {
                NatsRecordCommand.Name => await NatsRecordCommand.RunAsync(command, services, cancellationToken).ConfigureAwait(false),
                DumpCommands.CityBonusesName => await DumpCommands.CityBonusesAsync(command, services, cancellationToken).ConfigureAwait(false),
                DumpCommands.GameConstantsName => await DumpCommands.GameConstantsAsync(command, services, cancellationToken).ConfigureAwait(false),
                _ => throw new CliUsageException($"Unknown command '{command.Command}'."),
            };
        }
        catch (CliUsageException ex)
        {
            await services.Error.WriteLineAsync(ex.Message).ConfigureAwait(false);
            await services.Error.WriteLineAsync(Usage).ConfigureAwait(false);
            return UsageError;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException
                                       or System.Xml.XmlException or System.Text.Json.JsonException)
        {
            // Bad or unreadable input data, or an output path that cannot be written: say what and where,
            // without a stack trace.
            await services.Error.WriteLineAsync($"Error: {ex.Message}").ConfigureAwait(false);
            return Failed;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await services.Error.WriteLineAsync("Cancelled.").ConfigureAwait(false);
            return Cancelled;
        }
    }
}

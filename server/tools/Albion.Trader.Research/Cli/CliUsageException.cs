namespace Albion.Trader.Research.Cli;

/// <summary>The command line was wrong; the message is shown to the user together with the usage text.</summary>
internal sealed class CliUsageException : Exception
{
    public CliUsageException()
    {
    }

    public CliUsageException(string message)
        : base(message)
    {
    }

    public CliUsageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

namespace Albion.Trader.Research;

/// <summary>
/// Resolves the data directory (HANDOFF.md 6.2): <c>ALBION_TRADER_HOME</c> when set; otherwise
/// <c>%LOCALAPPDATA%\AlbionTrader</c> on Windows and <c>${XDG_DATA_HOME:-~/.local/share}/albion-trader</c> elsewhere.
/// </summary>
internal static class DataDirectory
{
    public const string HomeVariable = "ALBION_TRADER_HOME";
    public const string XdgDataHomeVariable = "XDG_DATA_HOME";

    public static string Resolve(
        Func<string, string?> getEnvironmentVariable,
        bool isWindows,
        string localApplicationData,
        string userProfile)
    {
        var configured = getEnvironmentVariable(HomeVariable);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        if (isWindows)
        {
            return Path.Combine(localApplicationData, "AlbionTrader");
        }

        var xdgDataHome = getEnvironmentVariable(XdgDataHomeVariable);
        var dataHome = string.IsNullOrWhiteSpace(xdgDataHome)
            ? Path.Combine(userProfile, ".local", "share")
            : xdgDataHome;
        return Path.Combine(dataHome, "albion-trader");
    }
}

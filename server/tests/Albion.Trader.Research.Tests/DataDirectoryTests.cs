namespace Albion.Trader.Research.Tests;

public sealed class DataDirectoryTests
{
    private static Func<string, string?> Env(params (string Name, string? Value)[] values) =>
        name => values.FirstOrDefault(v => v.Name == name).Value;

    [Fact]
    public void The_home_variable_wins_on_every_platform()
    {
        DataDirectory.Resolve(Env(("ALBION_TRADER_HOME", "D:/albion")), isWindows: true, "C:/local", "C:/me").ShouldBe("D:/albion");
        DataDirectory.Resolve(Env(("ALBION_TRADER_HOME", "/srv/albion")), isWindows: false, "", "/home/me").ShouldBe("/srv/albion");
    }

    [Fact]
    public void Windows_uses_local_app_data() =>
        DataDirectory.Resolve(Env(("ALBION_TRADER_HOME", " ")), isWindows: true, "C:/local", "C:/me")
            .ShouldBe(Path.Combine("C:/local", "AlbionTrader"));

    [Fact]
    public void Elsewhere_uses_xdg_data_home_when_set() =>
        DataDirectory.Resolve(Env(("XDG_DATA_HOME", "/data")), isWindows: false, "", "/home/me")
            .ShouldBe(Path.Combine("/data", "albion-trader"));

    [Fact]
    public void Elsewhere_falls_back_to_dot_local_share() =>
        DataDirectory.Resolve(Env(), isWindows: false, "", "/home/me")
            .ShouldBe(Path.Combine("/home/me", ".local", "share", "albion-trader"));
}

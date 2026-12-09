namespace Albion.Trader.Research.Dumps;

/// <summary>One hideout power level from <c>hideouts.xml</c>; level 1 grants no crafting bonus.</summary>
internal sealed record HideoutPowerLevel(int Level, decimal GeneralistBonus, decimal SpecialistBonus);

internal static class HideoutPowerLevels
{
    public static IReadOnlyList<HideoutPowerLevel> Read(TextReader xml) =>
        XmlDump.LoadRoot(xml)
            .Descendants("powerlevel")
            .Select(level => new HideoutPowerLevel(
                XmlDump.RequiredInt(level, "level"),
                XmlDump.OptionalDecimal(level, "generalistcraftingbonus") ?? 0m,
                XmlDump.OptionalDecimal(level, "specialistcraftingbonus") ?? 0m))
            .OrderBy(level => level.Level)
            .ToArray();
}

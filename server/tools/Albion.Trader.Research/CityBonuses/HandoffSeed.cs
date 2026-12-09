namespace Albion.Trader.Research.CityBonuses;

/// <summary>A row of the seed table in HANDOFF.md 4.4, translated to the dump's category keys.</summary>
internal sealed record SeedCity(
    string Name,
    string? RefiningCategory,
    decimal RefiningBonus,
    IReadOnlyList<string> CraftingCategories,
    decimal CraftingBonus);

/// <summary>
/// The city-bonus seed table of HANDOFF.md 4.4, kept only as the baseline the generated table is compared
/// against. The translation from the handoff's English names to category keys is part of the comparison:
/// "Wood → Planks" is <c>wood</c>, "Off-hands" is <c>offhand</c>, "Potions" is <c>potion</c>, and so on.
/// Brecilien is absent because the seed marks it [VERIFY].
/// </summary>
internal static class HandoffSeed
{
    private const decimal Refining = 0.40m;
    private const decimal Crafting = 0.15m;

    public static IReadOnlyList<SeedCity> Cities { get; } =
    [
        new("Fort Sterling", "wood", Refining, ["hammer", "spear", "holystaff", "plate_helmet", "cloth_armor"], Crafting),
        new("Lymhurst", "fiber", Refining, ["sword", "bow", "arcanestaff", "leather_helmet", "leather_shoes"], Crafting),
        new("Bridgewatch", "rock", Refining, ["crossbow", "dagger", "cursestaff", "plate_armor", "cloth_shoes"], Crafting),
        new("Martlock", "hide", Refining, ["axe", "quarterstaff", "froststaff", "plate_shoes", "offhand"], Crafting),
        new("Thetford", "ore", Refining, ["mace", "naturestaff", "firestaff", "leather_armor", "cloth_helmet"], Crafting),
        new("Caerleon", null, Refining, ["gatherergear", "tools", "food", "potion"], Crafting),
    ];
}

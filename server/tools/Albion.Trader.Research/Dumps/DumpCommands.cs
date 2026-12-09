using Albion.Trader.Research.CityBonuses;
using Albion.Trader.Research.Cli;

namespace Albion.Trader.Research.Dumps;

/// <summary>
/// <c>city-bonuses</c> and <c>game-constants</c>: generate knowledge-base pages from a downloaded dump.
/// Both write to <c>--out</c> when given, otherwise to standard output.
/// </summary>
internal static class DumpCommands
{
    public const string CityBonusesName = "city-bonuses";
    public const string GameConstantsName = "game-constants";
    public const string CityBonusesUsage = "city-bonuses [--dump <dir>] [--out <file.md>]";
    public const string GameConstantsUsage = "game-constants [--dump <dir>] [--out <file.md>]";

    private const string SubcategoryKeyPrefix = "@MARKETPLACEGUI_ROLLOUT_SHOPSUBCATEGORY_";
    private const string CategoryKeyPrefix = "@MARKETPLACEGUI_ROLLOUT_SHOPCATEGORY_";

    public static async Task<int> CityBonusesAsync(CommandLine command, ResearchServices services, CancellationToken cancellationToken)
    {
        command.EnsureOnly("dump", "out");
        var dump = DumpSource.Resolve(command.GetString("dump"), services.DataDirectory);

        CraftingModifiersFile modifiers;
        using (var reader = dump.OpenText("craftingmodifiers.xml"))
        {
            modifiers = CraftingModifiersFile.Read(reader);
        }

        WorldIndex world;
        using (var stream = dump.OpenRead("formatted/world.json"))
        {
            world = WorldIndex.Read(stream);
        }

        var categories = modifiers.Locations.SelectMany(l => l.Modifiers).Select(m => m.Category).Distinct(StringComparer.Ordinal).ToArray();
        IReadOnlyDictionary<string, string> labels;
        using (var reader = dump.OpenText("localization.xml"))
        {
            labels = CategoryLabels(categories, reader);
        }

        IReadOnlyList<ItemSummary> items;
        using (var reader = dump.OpenText("items.xml"))
        {
            items = [.. ItemCatalog.Read(reader)];
        }

        IReadOnlyList<HideoutPowerLevel> hideouts;
        using (var reader = dump.OpenText("hideouts.xml"))
        {
            hideouts = HideoutPowerLevels.Read(reader);
        }

        GameDataConstants constants;
        using (var reader = dump.OpenText("gamedata.xml"))
        {
            constants = GameDataConstants.Read(reader);
        }

        var markdown = CityBonusReport.Render(new CityBonusInputs(
            dump.Sha, dump.CommittedAt, modifiers, world, labels, items, hideouts, constants.FocusCraftingEfficiency));
        await WriteAsync(command, services, markdown, cancellationToken).ConfigureAwait(false);
        return ResearchCli.Ok;
    }

    public static async Task<int> GameConstantsAsync(CommandLine command, ResearchServices services, CancellationToken cancellationToken)
    {
        command.EnsureOnly("dump", "out");
        var dump = DumpSource.Resolve(command.GetString("dump"), services.DataDirectory);
        GameDataConstants constants;
        using (var reader = dump.OpenText("gamedata.xml"))
        {
            constants = GameDataConstants.Read(reader);
        }

        await WriteAsync(command, services, GameConstantsReport.Render(constants, dump.Sha, dump.CommittedAt), cancellationToken).ConfigureAwait(false);
        return ResearchCli.Ok;
    }

    /// <summary>English label per category: the shop subcategory name first, then the shop category name, else the key itself.</summary>
    internal static IReadOnlyDictionary<string, string> CategoryLabels(IReadOnlyCollection<string> categories, TextReader localization)
    {
        var keys = categories
            .SelectMany(c => new[] { SubcategoryKeyPrefix + c.ToUpperInvariant(), CategoryKeyPrefix + c.ToUpperInvariant() })
            .ToHashSet(StringComparer.Ordinal);
        var texts = LocalizationReader.Read(localization, keys);
        return categories.ToDictionary(
            c => c,
            c => texts.GetValueOrDefault(SubcategoryKeyPrefix + c.ToUpperInvariant())
                 ?? texts.GetValueOrDefault(CategoryKeyPrefix + c.ToUpperInvariant())
                 ?? c,
            StringComparer.Ordinal);
    }

    private static async Task WriteAsync(CommandLine command, ResearchServices services, string markdown, CancellationToken cancellationToken)
    {
        var output = command.GetString("out");
        if (output is null)
        {
            await services.Out.WriteAsync(markdown).ConfigureAwait(false);
            return;
        }

        // A root path has no parent; writing to it then fails with a clear access error.
        var fullPath = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? fullPath);

        await File.WriteAllTextAsync(output, markdown, cancellationToken).ConfigureAwait(false);
        await services.Out.WriteLineAsync($"Wrote {output}").ConfigureAwait(false);
    }
}

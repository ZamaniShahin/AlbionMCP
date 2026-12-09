using System.Globalization;
using System.Text;
using Albion.Trader.Research.CityBonuses;
using Albion.Trader.Research.Dumps;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.CityBonuses;

public sealed class CityBonusReportTests
{
    private static readonly Dictionary<string, string> Labels = new(StringComparer.Ordinal)
    {
        ["mace"] = "Maces",
        ["knuckles"] = "War Gloves",
        ["tools"] = "Tools",
    };

    /// <summary>The six resource return rates of HANDOFF.md 4.4 that any RRR implementation must reproduce.</summary>
    [Theory]
    [InlineData(0.18, "15.3")]
    [InlineData(0.33, "24.8")]
    [InlineData(0.58, "36.7")]
    [InlineData(0.77, "43.5")]
    [InlineData(0.92, "47.9")]
    [InlineData(1.17, "53.9")]
    public void Rrr_reproduces_the_handoff_oracle(double bonus, string percent) =>
        (CityBonusReport.Rrr((decimal)bonus) * 100m).ToString("0.0", CultureInfo.InvariantCulture).ShouldBe(percent);

    [Fact]
    public void Renders_cities_with_their_market_ids_and_return_rates()
    {
        var md = CityBonusReport.Render(Inputs());

        md.ShouldStartWith("# Production bonuses by location");
        md.ShouldContain("from ao-bin-dumps `abc123` (committed 2026-11-26T11:59:59Z).");
        md.ShouldContain("+0.59 when using focus");
        md.ShouldContain("| Thetford | 0000 | 0007 | 0.18 | 0.18 | ore +0.40 | Maces +0.15, naturestaff +0.15, firestaff +0.15, leather_armor +0.15, cloth_helmet +0.15 | meat_pig +0.10 |");
        md.ShouldContain("| Caerleon | 3003 | 3005 | 0.18 | 0.18 | — | gatherergear +0.15, Tools +0.15, food +0.15, War Gloves +0.15 | — |");

        md.ShouldContain("| Thetford | refining, other resources | 0.18 | 15.3% | 0.77 | 43.5% |");
        md.ShouldContain("| Thetford | refining, bonus resource | 0.58 | 36.7% | 1.17 | 53.9% |");
        md.ShouldContain("| Thetford | crafting, bonus categories | 0.33 | 24.8% | 0.92 | 47.9% |");
        md.ShouldNotContain("| Caerleon | refining, bonus resource");
        md.ShouldContain("| Caerleon | crafting, bonus categories | 0.33 |");
    }

    [Fact]
    public void Omits_the_commit_date_when_the_dump_has_none() =>
        CityBonusReport.Render(Inputs() with { DumpCommittedAt = null })
            .ShouldContain("from ao-bin-dumps `abc123`. Do not edit by hand");

    [Fact]
    public void Renders_rests_outlands_roads_and_hideouts()
    {
        var md = CityBonusReport.Render(Inputs());

        md.ShouldContain("| Arthur's Rest | 4300 | — | 0.15 | 0.18 | — | sword +0.15 | — |");
        md.ShouldContain("| Continent | Biome | Refining base | Crafting categories | Q1 | Q2 | — |");
        md.ShouldContain("| OUTLANDS | — | — | spear | — | — | +0.02 |");
        md.ShouldContain("| OUTLANDS | SWAMP | 0.15 | Maces | +0.01 | +0.06 | — |");
        md.ShouldContain("2 zones (`TNL-*`). Refining base: 0.10; no crafting base.");
        md.ShouldContain("| wood | 1 | +0.10 | +0.01 |");
        md.ShouldContain("| — | 1 | — | +0.01 |");
        md.ShouldContain("| 1 | 0.00 | 0.00 |");
        md.ShouldContain("| 2 | 0.06 | 0.0375 |");
    }

    [Fact]
    public void Renders_the_category_legend_and_uncategorized_gear()
    {
        var md = CityBonusReport.Render(Inputs());

        md.ShouldContain("| `mace` | Maces | 1 | Thetford +0.15 |");
        md.ShouldContain("| `sword` | sword | 0 | Arthur's Rest +0.15 |");
        md.ShouldContain("| `bow` | bow | 0 | no named location (Outlands zones or Roads of Avalon only) |");
        md.ShouldContain("| `spear` | spear | 0 | no named location (Outlands zones or Roads of Avalon only) |");
        md.ShouldContain("| accessories/bag | 1 | T4_BAG_INSIGHT |");
        md.ShouldNotContain("UNIQUE_HELMET_VANITY |");
    }

    [Fact]
    public void Lists_every_location_sharing_the_best_value()
    {
        var md = CityBonusReport.Render(Inputs(Modifiers(
            """<craftinglocation clusterid="0000"><craftingmodifier name="mace" value="0.15" /></craftinglocation>""",
            """<craftinglocation clusterid="4300"><craftingmodifier name="mace" value="0.15" /></craftinglocation>""")));

        md.ShouldContain("| `mace` | Maces | 1 | Thetford, Arthur's Rest +0.15 |");
    }

    [Fact]
    public void Says_so_when_a_dump_has_no_zones_roads_or_uncategorized_gear()
    {
        var md = CityBonusReport.Render(Inputs(
            Modifiers("""<craftinglocation clusterid="0000"><refiningbonus value="0.18" /><craftingmodifier name="meat_pig" value="0.10" /></craftinglocation>"""),
            items: []));

        md.ShouldContain("No zone-class entries in this dump.");
        md.ShouldContain("No Roads of Avalon zones in this dump.");
        md.ShouldContain("None in this dump.");
        md.ShouldContain("| Thetford | 0000 | 0007 | 0.18 | — | — | — | meat_pig +0.10 |");
        md.ShouldContain("| Thetford | crafting, other categories | 0.00 | 0.0% | 0.59 | 37.1% |");
        md.ShouldNotContain("bonus resource");
        md.ShouldNotContain("bonus categories");
    }

    [Fact]
    public void Names_an_unknown_cluster_by_its_id()
    {
        var md = CityBonusReport.Render(Inputs(Modifiers("""<craftinglocation clusterid="9999"><craftingbonus value="0.18" /></craftinglocation>""")));

        md.ShouldContain("| 9999 | 9999 | — | — | 0.18 | — | — | — |");
    }

    [Fact]
    public void Compare_finds_a_city_that_matches_the_seed()
    {
        var comparisons = CityBonusReport.Compare(Inputs());

        var thetford = comparisons.Single(c => c.City == "Thetford");
        thetford.Matches.ShouldBeTrue();
        thetford.Differences.ShouldBeEmpty();
        comparisons.Single(c => c.City == "Lymhurst").Differences.ShouldBe(["not found in craftingmodifiers.xml"]);
        comparisons.Single(c => c.City == "Caerleon").Differences.ShouldBe(
        [
            "seed crafting potion is not a bonus here",
            "dump adds crafting War Gloves +0.15",
        ]);

        var md = CityBonusReport.Render(Inputs());
        md.ShouldContain("| Thetford | matches | — |");
        md.ShouldContain("| Caerleon | differs | seed crafting potion is not a bonus here; dump adds crafting War Gloves +0.15 |");
    }

    [Fact]
    public void Compare_reports_each_kind_of_difference()
    {
        var inputs = Inputs(Modifiers(
            """
            <craftinglocation clusterid="0000">
              <craftingmodifier name="ore" value="0.35" />
              <craftingmodifier name="mace" value="0.20" />
              <craftingmodifier name="firestaff" value="0.15" />
              <craftingmodifier name="leather_armor" value="0.15" />
              <craftingmodifier name="cloth_helmet" value="0.15" />
              <craftingmodifier name="knuckles" value="0.15" />
            </craftinglocation>
            """,
            """<craftinglocation clusterid="3003"><craftingmodifier name="ore" value="0.40" /></craftinglocation>"""));

        var comparisons = CityBonusReport.Compare(inputs);

        comparisons.Single(c => c.City == "Thetford").Differences.ShouldBe(
        [
            "refining ore is +0.35, seed says +0.40",
            "crafting Maces is +0.20, seed says +0.15",
            "seed crafting naturestaff is not a bonus here",
            "dump adds crafting War Gloves +0.15",
        ]);
        comparisons.Single(c => c.City == "Caerleon").Differences.ShouldContain("dump adds refining ore +0.40");
    }

    [Fact]
    public void Compare_reports_a_refining_bonus_on_another_resource()
    {
        var inputs = Inputs(Modifiers("""<craftinglocation clusterid="0000"><craftingmodifier name="wood" value="0.40" /></craftinglocation>"""));

        CityBonusReport.Compare(inputs).Single(c => c.City == "Thetford").Differences[0].ShouldBe("seed refining ore is not a bonus here");
    }

    private static CraftingModifiersFile Modifiers(params string[] locations) =>
        CraftingModifiersFile.Read(new StringReader(
            $"""<craftingmodifiers><refiningcategory><item category="ore" /><item category="wood" /></refiningcategory>{string.Concat(locations)}</craftingmodifiers>"""));

    private static CityBonusInputs Inputs(CraftingModifiersFile? modifiers = null, IReadOnlyList<ItemSummary>? items = null)
    {
        using var world = new MemoryStream(Encoding.UTF8.GetBytes(DumpFixtures.World));
        return new CityBonusInputs(
            "abc123",
            DumpFixtures.CommittedAt,
            modifiers ?? CraftingModifiersFile.Read(new StringReader(DumpFixtures.CraftingModifiers)),
            WorldIndex.Read(world),
            Labels,
            items ?? [.. ItemCatalog.Read(new StringReader(DumpFixtures.Items))],
            HideoutPowerLevels.Read(new StringReader(DumpFixtures.Hideouts)),
            FocusBonus: 0.59m);
    }
}

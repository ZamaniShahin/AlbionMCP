using Albion.Trader.Research.Dumps;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.Dumps;

public sealed class GameConstantsReportTests
{
    private static readonly GameDataConstants Constants = GameDataConstants.Read(new StringReader(DumpFixtures.GameData));

    [Fact]
    public void Renders_the_marketplace_table_with_dump_paths()
    {
        var md = GameConstantsReport.Render(Constants, "abc123", DumpFixtures.CommittedAt);

        md.ShouldStartWith("# Game constants from the dumps");
        md.ShouldContain("from ao-bin-dumps `abc123` (committed 2026-11-26T11:59:59Z).");
        md.ShouldContain("| Setup fee, buy and sell orders | 2.5% | `MarketPlace/TaxValues/TaxFactor[@name='setupfee']` |");
        md.ShouldContain("| Transaction (sales) tax | 8% |");
        md.ShouldContain("| Smuggler's Network setup fee | 1.5% |");
        md.ShouldContain("| Smuggler's Network distance fee | 4% per zone, at most 10 zones (40%) | `MarketPlace/Settings/Entry[@name='distancefeefactor'], Entry[@name='maxdistance']` |");
        md.ShouldContain("| Minimum tax | 1 silver |");
        md.ShouldContain("| Order durations offered | 12 h, 1 d, 7 d, 30 d |");
    }

    [Fact]
    public void Renders_focus_quality_and_reroll_tables()
    {
        var md = GameConstantsReport.Render(Constants, "abc123", committedAt: null);

        md.ShouldNotContain("(committed");
        md.ShouldContain("| Focus: production bonus added to B | +0.59 |");
        md.ShouldContain("| Focus cost-reduction constant | 1.00695555005672 (constant^100 = 2.000000) |");
        md.ShouldContain("| Item value → fame factor | 1.5 from tier 3 |");
        md.ShouldContain("| 1 Normal | 689 | 68.9% |");
        md.ShouldContain("| 5 Masterpiece | 1 | 0.1% |");
        md.ShouldContain("| 1 Normal | 0.0% | 80.0% | 15.0% | 4.95% | 0.05% | no | 4.4 |");
        md.ShouldContain("| 4 Excellent | 0.0% | 0.0% | 0.0% | 99.5% | 0.5% | no | 27.5 |");
    }

    [Fact]
    public void Marks_drops_missing_outcomes_missing_costs_and_unknown_qualities()
    {
        var odd = Constants with
        {
            RerollQualityChances =
            [
                new RerollOutcome(3, [new QualityWeight(2, 1), new QualityWeight(3, 3)]),
                new RerollOutcome(9, [new QualityWeight(5, 0)]),
                new RerollOutcome(0, []),
            ],
            RerollCosts = [],
            OrderDurationsHours = [36],
        };

        var md = GameConstantsReport.Render(odd, "abc123", null);

        md.ShouldContain("| 3 Outstanding | — | 25.0% | 75.0% | — | — | yes | — |");
        md.ShouldContain("| 9 ? | — | — | — | — | — | no | — |");
        md.ShouldContain("| 0 ? | — | — | — | — | — | no | — |");
        md.ShouldContain("| Order durations offered | 36 h |");
    }

    [Theory]
    [InlineData("a|b", "a\\|b")]
    [InlineData("plain", "plain")]
    public void Cell_escapes_pipes_so_they_cannot_end_a_table_cell(string text, string expected) =>
        GameConstantsReport.Cell(text).ShouldBe(expected);
}

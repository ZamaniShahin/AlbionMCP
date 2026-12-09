using Albion.Trader.Research.Dumps;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.Dumps;

public sealed class GameDataConstantsTests
{
    [Fact]
    public void Reads_every_constant_from_its_own_element()
    {
        var c = GameDataConstants.Read(new StringReader(DumpFixtures.GameData));

        // The decoy <TaxValues> outside <MarketPlace> (0.99) must not be picked up.
        c.SetupFee.ShouldBe(0.025m);
        c.TransactionTax.ShouldBe(0.08m);
        c.SmugglerSetupFee.ShouldBe(0.015m);
        c.SmugglerTransactionTax.ShouldBe(0.08m);
        c.SmugglerDistanceFeeFactor.ShouldBe(0.04m);
        c.SmugglerMaxDistance.ShouldBe(10);
        c.MinimumTax.ShouldBe(1m);
        c.OrderDurationsHours.ShouldBe([12, 24, 168, 720]);
        c.ItemValueToNutrition.ShouldBe(0.1125m);
        c.FocusCostReductionConstant.ShouldBe(1.00695555005672m);
        c.FocusCraftingEfficiency.ShouldBe(0.59m);
        c.FocusCraftingQuality.ShouldBe(50m);
        c.CraftingQualityChances.Select(q => q.Weight).ShouldBe([689, 250, 50, 10, 1]);
        c.RerollQualityChances.Select(r => r.FromQuality).ShouldBe([1, 4]);
        c.RerollQualityChances[0].Results.ShouldContain(new QualityWeight(2, 1600));
        c.RerollCosts.ShouldBe([new RerollCostModifier(1, 4.4m), new RerollCostModifier(4, 27.5m)]);
        c.RepairSilverModifier.ShouldBe(16.5m);
        c.ItemValueToFameFactor.ShouldBe(1.5m);
        c.FameProgressionStartTier.ShouldBe(3);
    }

    [Theory]
    [InlineData("<ItemValueToNutrition factor=\"0.1125\" />", "", "<AO-GameData> has no <ItemValueToNutrition>.")]
    [InlineData("<ItemValueToNutrition factor=\"0.1125\" />", "<ItemValueToNutrition factor=\"0.1125\" /><ItemValueToNutrition factor=\"1\" />", "has more than one <ItemValueToNutrition>.")]
    [InlineData("<TaxFactor name=\"transactiontax\" value=\"0.08\" />", "", "<TaxValues> has no <TaxFactor name=\"transactiontax\">.")]
    [InlineData("durationInHrs=\"12\"", "durationInHrs=\"12h\"", "attribute 'durationInHrs' is not a whole number: '12h'")]
    [InlineData("<CraftingQuality bonus=\"50\" />", "<CraftingQuality />", "<CraftingQuality> is missing the 'bonus' attribute.")]
    [InlineData("<Modifier silver=\"16.5\"/>", "<Modifier silver=\"x\"/>", "<Modifier> attribute 'silver' is not a number: 'x'")]
    public void Names_the_element_when_the_file_changed_shape(string find, string replace, string message)
    {
        DumpFixtures.GameData.ShouldContain(find);

        Should.Throw<InvalidDataException>(() => GameDataConstants.Read(new StringReader(DumpFixtures.GameData.Replace(find, replace, StringComparison.Ordinal))))
            .Message.ShouldContain(message);
    }
}

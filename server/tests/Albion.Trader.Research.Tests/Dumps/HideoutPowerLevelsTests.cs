using Albion.Trader.Research.Dumps;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.Dumps;

public sealed class HideoutPowerLevelsTests
{
    [Fact]
    public void Reads_the_levels_in_order_with_missing_bonuses_as_zero() =>
        HideoutPowerLevels.Read(new StringReader(DumpFixtures.Hideouts)).ShouldBe(
        [
            new HideoutPowerLevel(1, 0m, 0m),
            new HideoutPowerLevel(2, 0.06m, 0.0375m),
        ]);

    [Theory]
    [InlineData("<powerlevel />", "missing the 'level' attribute")]
    [InlineData("<powerlevel level=\"two\" />", "is not a whole number: 'two'")]
    [InlineData("<powerlevel level=\"2\" generalistcraftingbonus=\"x\" />", "'generalistcraftingbonus' is not a number")]
    public void Rejects_a_malformed_level(string level, string message) =>
        Should.Throw<InvalidDataException>(() => HideoutPowerLevels.Read(new StringReader($"<hideouts>{level}</hideouts>")))
            .Message.ShouldContain(message);
}

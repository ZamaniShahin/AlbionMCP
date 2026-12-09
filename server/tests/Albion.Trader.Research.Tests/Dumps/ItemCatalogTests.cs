using Albion.Trader.Research.Dumps;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.Dumps;

public sealed class ItemCatalogTests
{
    [Fact]
    public void Streams_every_top_level_item_with_its_shop_and_crafting_fields()
    {
        var items = ItemCatalog.Read(new StringReader(DumpFixtures.Items)).ToArray();

        items.Select(i => i.UniqueName).ShouldBe(["T4_MAIN_MACE", "T4_BAG_INSIGHT", "UNIQUE_HELMET_VANITY", "T4_METALBAR"]);
        items[0].ShouldBe(new ItemSummary("T4_MAIN_MACE", "weapon", "melee", "mace", "mace", IsCraftable: true));
        items[1].CraftingCategory.ShouldBeNull();
        items[3].ShouldBe(new ItemSummary("T4_METALBAR", "simpleitem", "resources", "metalbar", null, IsCraftable: false));
    }

    [Fact]
    public void Leaves_absent_shop_fields_empty() =>
        // The reader streams its input once, so materialise before asserting.
        ItemCatalog.Read(new StringReader("<items><simpleitem uniquename=\"T1_CARROT\" /></items>")).ToArray()
            .ShouldHaveSingleItem()
            .ShouldBe(new ItemSummary("T1_CARROT", "simpleitem", null, null, null, IsCraftable: false));

    [Theory]
    [InlineData("<items />")]
    [InlineData("<items></items>")]
    [InlineData("<items><shopcategories /></items>")]
    public void A_file_without_items_yields_nothing(string xml) =>
        ItemCatalog.Read(new StringReader(xml)).ShouldBeEmpty();

    [Theory]
    [InlineData("weapon", "T4_MAIN_MACE", true, true)]
    [InlineData("equipmentitem", "T4_BAG", true, true)]
    [InlineData("equipmentitem", "UNIQUE_HELMET_VANITY", true, false)]
    [InlineData("weapon", "T4_MAIN_MACE", false, false)]
    [InlineData("simpleitem", "T4_METALBAR", true, false)]
    [InlineData("consumableitem", "T4_POTION_HEAL", true, false)]
    public void Craftable_gear_is_a_craftable_weapon_or_equipment_that_is_not_unique(string kind, string name, bool craftable, bool expected) =>
        new ItemSummary(name, kind, null, null, null, craftable).IsCraftableGear.ShouldBe(expected);
}

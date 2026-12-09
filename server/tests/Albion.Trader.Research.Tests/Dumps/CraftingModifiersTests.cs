using System.Xml;
using Albion.Trader.Research.Dumps;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.Dumps;

public sealed class CraftingModifiersTests
{
    private static readonly CraftingModifiersFile Fixture = CraftingModifiersFile.Read(new StringReader(DumpFixtures.CraftingModifiers));

    [Fact]
    public void Reads_the_refining_categories()
    {
        Fixture.RefiningCategories.ShouldBe(["ore", "wood"]);
        Fixture.IsRefiningCategory("ore").ShouldBeTrue();
        Fixture.IsRefiningCategory("mace").ShouldBeFalse();
    }

    [Fact]
    public void Reads_a_city_keyed_by_cluster()
    {
        var thetford = Fixture.Locations.Single(l => l.ClusterId == "0000");

        thetford.Zone.ShouldBeNull();
        thetford.RefiningBase.ShouldBe(0.18m);
        thetford.RefiningIslandValue.ShouldBe(0m);
        thetford.CraftingBase.ShouldBe(0.18m);
        thetford.CraftingIslandValue.ShouldBe(0m);
        thetford.Modifiers.Count.ShouldBe(7);
        thetford.ModifierFor("ore").ShouldBe(0.40m);
        thetford.ModifierFor("sword").ShouldBeNull();
        thetford.IsRoadsOfAvalon.ShouldBeFalse();
    }

    [Fact]
    public void Reads_zone_classes_and_roads_zones()
    {
        var swampQ2 = Fixture.Locations.Single(l => l.Zone?.Quality == "Q2");
        swampQ2.ClusterId.ShouldBeNull();
        swampQ2.Zone.ShouldBe(new ZoneClass("OUTLANDS", "SWAMP", "Q2"));
        swampQ2.CraftingBase.ShouldBeNull();
        swampQ2.IsRoadsOfAvalon.ShouldBeFalse();

        var anyOutlands = Fixture.Locations.Single(l => l.Zone is { Biome: null });
        anyOutlands.Zone!.Quality.ShouldBeNull();
        anyOutlands.RefiningBase.ShouldBeNull();

        Fixture.Locations.Count(l => l.IsRoadsOfAvalon).ShouldBe(2);
    }

    [Theory]
    [InlineData("<craftinglocation><craftingbonus value=\"0.1\" /></craftinglocation>", "neither a 'clusterid' nor a 'continent'")]
    [InlineData("<craftinglocation clusterid=\"0000\" continent=\"OUTLANDS\" />", "also has a 'continent'")]
    [InlineData("<craftinglocation clusterid=\"0000\"><craftingmodifier value=\"0.1\" /></craftinglocation>", "<craftingmodifier> is missing the 'name' attribute.")]
    [InlineData("<craftinglocation clusterid=\"0000\"><craftingmodifier name=\"ore\" value=\"lots\" /></craftinglocation>", "attribute 'value' is not a number: 'lots'")]
    [InlineData("<craftinglocation clusterid=\"0000\"><craftingbonus value=\"0,18\" /></craftinglocation>", "<craftingbonus> attribute 'value' is not a number")]
    [InlineData("<refiningcategory><item /></refiningcategory>", "<item> is missing the 'category' attribute.")]
    public void Rejects_entries_that_do_not_have_the_expected_shape(string body, string message) =>
        Should.Throw<InvalidDataException>(() => CraftingModifiersFile.Read(new StringReader($"<craftingmodifiers>{body}</craftingmodifiers>")))
            .Message.ShouldContain(message);

    [Fact]
    public void A_document_without_root_element_is_an_xml_error() =>
        Should.Throw<XmlException>(() => CraftingModifiersFile.Read(new StringReader("")));

    [Fact]
    public void A_document_type_definition_is_refused() =>
        Should.Throw<XmlException>(() => CraftingModifiersFile.Read(new StringReader(
            "<!DOCTYPE craftingmodifiers [<!ENTITY x \"y\">]><craftingmodifiers />")));

    [Fact]
    public void RequiredInt_accepts_only_unsigned_whole_numbers()
    {
        var element = new System.Xml.Linq.XElement("powerlevel", new System.Xml.Linq.XAttribute("level", "7"), new System.Xml.Linq.XAttribute("bad", "-1"));

        XmlDump.RequiredInt(element, "level").ShouldBe(7);
        Should.Throw<InvalidDataException>(() => XmlDump.RequiredInt(element, "bad")).Message.ShouldContain("is not a whole number: '-1'");
        Should.Throw<InvalidDataException>(() => XmlDump.RequiredInt(element, "missing")).Message.ShouldContain("missing the 'missing' attribute");
    }
}

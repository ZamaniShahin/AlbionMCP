using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace Albion.Trader.Research.Dumps;

/// <summary>A production bonus for one category (a shop category or subcategory key such as <c>sword</c> or <c>ore</c>).</summary>
internal sealed record CraftingModifier(string Category, decimal Value);

/// <summary>A class of zones rather than one cluster, e.g. every Outlands swamp zone of quality Q3.</summary>
internal sealed record ZoneClass(string Continent, string? Biome, string? Quality);

/// <summary>
/// One <c>&lt;craftinglocation&gt;</c> of <c>craftingmodifiers.xml</c>: the base refining and crafting
/// bonuses (either may be absent), their island values, and the category modifiers. A location is keyed
/// either by one cluster (<see cref="ClusterId"/>, e.g. a city) or by a class of zones (<see cref="Zone"/>,
/// e.g. the Outlands by biome and quality); exactly one of the two is set.
/// </summary>
internal sealed record CraftingLocation(
    string? ClusterId,
    ZoneClass? Zone,
    decimal? RefiningBase,
    decimal? RefiningIslandValue,
    decimal? CraftingBase,
    decimal? CraftingIslandValue,
    IReadOnlyList<CraftingModifier> Modifiers)
{
    public decimal? ModifierFor(string category) =>
        Modifiers.FirstOrDefault(m => string.Equals(m.Category, category, StringComparison.Ordinal))?.Value;

    public bool IsRoadsOfAvalon => ClusterId?.StartsWith("TNL-", StringComparison.Ordinal) == true;
}

/// <summary>The parsed <c>craftingmodifiers.xml</c>.</summary>
internal sealed record CraftingModifiersFile(IReadOnlyList<string> RefiningCategories, IReadOnlyList<CraftingLocation> Locations)
{
    public bool IsRefiningCategory(string category) => RefiningCategories.Contains(category, StringComparer.Ordinal);

    public static CraftingModifiersFile Read(TextReader xml)
    {
        var root = XmlDump.LoadRoot(xml);

        var refiningCategories = root.Elements("refiningcategory")
            .Elements("item")
            .Select(item => XmlDump.RequiredAttribute(item, "category"))
            .ToArray();

        var locations = root.Elements("craftinglocation")
            .Select(location => new CraftingLocation(
                location.Attribute("clusterid")?.Value,
                ReadZoneClass(location),
                XmlDump.OptionalDecimal(location.Element("refiningbonus"), "value"),
                XmlDump.OptionalDecimal(location.Element("refiningbonus"), "islandvalue"),
                XmlDump.OptionalDecimal(location.Element("craftingbonus"), "value"),
                XmlDump.OptionalDecimal(location.Element("craftingbonus"), "islandvalue"),
                location.Elements("craftingmodifier")
                    .Select(modifier => new CraftingModifier(
                        XmlDump.RequiredAttribute(modifier, "name"),
                        XmlDump.RequiredDecimal(modifier, "value")))
                    .ToArray()))
            .ToArray();

        return new CraftingModifiersFile(refiningCategories, locations);
    }

    private static ZoneClass? ReadZoneClass(XElement location)
    {
        var clusterId = location.Attribute("clusterid")?.Value;
        var continent = location.Attribute("continent")?.Value;
        if (clusterId is null && continent is null)
        {
            throw new InvalidDataException("<craftinglocation> has neither a 'clusterid' nor a 'continent' attribute.");
        }

        if (clusterId is not null && continent is not null)
        {
            throw new InvalidDataException($"<craftinglocation clusterid=\"{clusterId}\"> also has a 'continent' attribute.");
        }

        return continent is null
            ? null
            : new ZoneClass(continent, location.Attribute("biome")?.Value, location.Attribute("clusterquality")?.Value);
    }
}

/// <summary>Small helpers shared by the dump readers. The dumps are trusted local files, but malformed values still fail loudly.</summary>
internal static class XmlDump
{
    /// <summary>Loads a whole document; <see cref="XDocument.Load(XmlReader)"/> throws when there is no root element.</summary>
    public static XElement LoadRoot(TextReader xml)
    {
        using var reader = XmlReader.Create(xml, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader).Root!;
    }

    public static string RequiredAttribute(XElement element, string name) =>
        element.Attribute(name)?.Value
        ?? throw new InvalidDataException($"<{element.Name}> is missing the '{name}' attribute.");

    public static int RequiredInt(XElement element, string name)
    {
        var text = RequiredAttribute(element, name);
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new InvalidDataException($"<{element.Name}> attribute '{name}' is not a whole number: '{text}'.");
    }

    public static decimal RequiredDecimal(XElement element, string name) =>
        ParseDecimal(element, name, RequiredAttribute(element, name));

    public static decimal? OptionalDecimal(XElement? element, string name)
    {
        var text = element?.Attribute(name)?.Value;
        return text is null ? null : ParseDecimal(element!, name, text);
    }

    // Float, not Number: Number allows thousands separators, which would read "0,18" as 18.
    private static decimal ParseDecimal(XElement element, string name, string text) =>
        decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new InvalidDataException($"<{element.Name}> attribute '{name}' is not a number: '{text}'.");
}

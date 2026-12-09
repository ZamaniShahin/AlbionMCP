using System.Xml;
using System.Xml.Linq;

namespace Albion.Trader.Research.Dumps;

/// <summary>The fields of one <c>items.xml</c> entry that the city-bonus report needs.</summary>
internal sealed record ItemSummary(
    string UniqueName,
    string Kind,
    string? ShopCategory,
    string? ShopSubcategory,
    string? CraftingCategory,
    bool IsCraftable)
{
    /// <summary>Weapons and equipment a player crafts (vanity, internal and unique items excluded).</summary>
    public bool IsCraftableGear =>
        IsCraftable
        && Kind is "weapon" or "equipmentitem"
        && !UniqueName.StartsWith("UNIQUE_", StringComparison.Ordinal);
}

/// <summary>Streams the top-level entries of <c>items.xml</c> (about 10 MB) one element at a time.</summary>
internal static class ItemCatalog
{
    public static IEnumerable<ItemSummary> Read(TextReader xml)
    {
        using var reader = XmlReader.Create(xml, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true,
        });

        reader.MoveToContent();
        if (!reader.Read())
        {
            yield break;
        }

        while (!reader.EOF)
        {
            if (reader.NodeType != XmlNodeType.Element || reader.Depth != 1)
            {
                reader.Read();
                continue;
            }

            var element = (XElement)XNode.ReadFrom(reader);
            var uniqueName = element.Attribute("uniquename")?.Value;
            if (uniqueName is not null)
            {
                yield return new ItemSummary(
                    uniqueName,
                    element.Name.LocalName,
                    element.Attribute("shopcategory")?.Value,
                    element.Attribute("shopsubcategory1")?.Value,
                    element.Attribute("craftingcategory")?.Value,
                    element.Element("craftingrequirements") is not null);
            }
        }
    }
}

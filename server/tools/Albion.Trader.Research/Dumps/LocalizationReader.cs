using System.Xml;

namespace Albion.Trader.Research.Dumps;

/// <summary>
/// Streams <c>localization.xml</c> (about 75 MB) and returns the text of the requested keys in one
/// language, without loading the document.
/// </summary>
internal static class LocalizationReader
{
    public const string English = "EN-US";

    public static IReadOnlyDictionary<string, string> Read(TextReader xml, IReadOnlySet<string> keys, string language = English)
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        using var reader = XmlReader.Create(xml, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true,
        });

        while (found.Count < keys.Count && reader.ReadToFollowing("tu"))
        {
            var key = reader.GetAttribute("tuid");
            if (key is null || !keys.Contains(key))
            {
                continue;
            }

            var text = ReadTranslation(reader.ReadSubtree(), language);
            if (text is not null)
            {
                found.TryAdd(key, text);
            }
        }

        return found;
    }

    private static string? ReadTranslation(XmlReader unit, string language)
    {
        using (unit)
        {
            while (unit.ReadToFollowing("tuv"))
            {
                if (string.Equals(unit.GetAttribute("xml:lang"), language, StringComparison.OrdinalIgnoreCase)
                    && unit.ReadToDescendant("seg"))
                {
                    return unit.ReadElementContentAsString();
                }
            }

            return null;
        }
    }
}

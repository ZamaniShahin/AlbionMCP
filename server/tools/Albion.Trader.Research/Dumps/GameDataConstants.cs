using System.Xml.Linq;

namespace Albion.Trader.Research.Dumps;

internal sealed record QualityWeight(int Quality, int Weight);

internal sealed record RerollOutcome(int FromQuality, IReadOnlyList<QualityWeight> Results);

internal sealed record RerollCostModifier(int Quality, decimal Silver);

/// <summary>
/// Economy constants read from <c>gamedata.xml</c> (decision D5: dumps first, nothing hard-coded).
/// Each property names the dump path it comes from in <see cref="GameConstantsReport"/>.
/// </summary>
internal sealed record GameDataConstants(
    decimal SetupFee,
    decimal TransactionTax,
    decimal SmugglerSetupFee,
    decimal SmugglerTransactionTax,
    decimal SmugglerDistanceFeeFactor,
    int SmugglerMaxDistance,
    decimal MinimumTax,
    IReadOnlyList<int> OrderDurationsHours,
    decimal ItemValueToNutrition,
    decimal FocusCostReductionConstant,
    decimal FocusCraftingEfficiency,
    decimal FocusCraftingQuality,
    IReadOnlyList<QualityWeight> CraftingQualityChances,
    IReadOnlyList<RerollOutcome> RerollQualityChances,
    IReadOnlyList<RerollCostModifier> RerollCosts,
    decimal RepairSilverModifier,
    decimal ItemValueToFameFactor,
    int FameProgressionStartTier)
{
    public static GameDataConstants Read(TextReader xml)
    {
        var root = XmlDump.LoadRoot(xml);
        var market = Single(root, "MarketPlace");
        var taxes = Single(market, "TaxValues");
        var settings = Single(market, "Settings");
        var focus = Single(root, "ActionFocus");
        var fame = Single(root, "FameGainFactors");

        return new GameDataConstants(
            Named(taxes, "TaxFactor", "setupfee"),
            Named(taxes, "TaxFactor", "transactiontax"),
            Named(taxes, "TaxFactor", "smugglersetupfee"),
            Named(taxes, "TaxFactor", "smugglertransactiontax"),
            Named(settings, "Entry", "distancefeefactor"),
            (int)Named(settings, "Entry", "maxdistance"),
            Named(taxes, "AbsoluteTax", "minimumtax"),
            Single(market, "OrderDurations").Elements("Entry")
                .Select(entry => Integer(entry, "durationInHrs"))
                .ToArray(),
            XmlDump.RequiredDecimal(Single(root, "ItemValueToNutrition"), "factor"),
            XmlDump.RequiredDecimal(focus, "costreductionconstant"),
            XmlDump.RequiredDecimal(Single(focus, "CraftingEfficiency"), "bonus"),
            XmlDump.RequiredDecimal(Single(focus, "CraftingQuality"), "bonus"),
            Single(root, "CraftingQualityChances").Elements("QualityLevel")
                .Select(level => new QualityWeight(Integer(level, "level"), Integer(level, "weight")))
                .ToArray(),
            Single(root, "RerollQualityChances").Elements("InitialQuality")
                .Select(initial => new RerollOutcome(
                    Integer(initial, "level"),
                    initial.Elements("ResultQuality")
                        .Select(result => new QualityWeight(Integer(result, "level"), Integer(result, "weight")))
                        .ToArray()))
                .ToArray(),
            Single(Single(root, "RerollQuality"), "Items").Elements("CostModifier")
                .Select(modifier => new RerollCostModifier(Integer(modifier, "level"), XmlDump.RequiredDecimal(modifier, "silver")))
                .ToArray(),
            XmlDump.RequiredDecimal(Single(Single(Single(root, "Repair"), "Items"), "Modifier"), "silver"),
            XmlDump.RequiredDecimal(fame, "itemvaluetofameprogressionfactor"),
            Integer(fame, "progressionstarttier"));
    }

    /// <summary>The one descendant called <paramref name="name"/>; zero or several means the file changed shape.</summary>
    private static XElement Single(XElement parent, string name)
    {
        var matches = parent.Descendants(name).Take(2).ToArray();
        return matches.Length switch
        {
            0 => throw new InvalidDataException($"gamedata.xml: <{parent.Name}> has no <{name}>."),
            1 => matches[0],
            _ => throw new InvalidDataException($"gamedata.xml: <{parent.Name}> has more than one <{name}>."),
        };
    }

    private static decimal Named(XElement parent, string element, string name)
    {
        var match = parent.Elements(element).FirstOrDefault(e => string.Equals((string?)e.Attribute("name"), name, StringComparison.Ordinal))
            ?? throw new InvalidDataException($"gamedata.xml: <{parent.Name}> has no <{element} name=\"{name}\">.");
        return XmlDump.RequiredDecimal(match, "value");
    }

    private static int Integer(XElement element, string attribute) => XmlDump.RequiredInt(element, attribute);
}

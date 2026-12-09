namespace Albion.Trader.Research.Tests.Support;

/// <summary>
/// A small dump with the shapes of the real ao-bin-dumps files (checked against commit d277a5cf, 2026-11-26),
/// cut down to what the readers and reports use. Values are the real ones where a test depends on them.
/// </summary>
internal static class DumpFixtures
{
    public const string Sha = "d277a5cf8a76535f1dccadbf35b36350ae2665aa";
    public const string CommittedAt = "2026-11-26T11:59:59Z";

    public const string Manifest = $$"""
        { "sha": "{{Sha}}", "committedAt": "{{CommittedAt}}", "message": "Update bin dumps 2026-11-26", "files": [] }
        """;

    public const string GameData = """
        <?xml version="1.0" encoding="utf-8"?>
        <AO-GameData>
          <TaxValues><TaxFactor name="setupfee" value="0.99" /></TaxValues>
          <MarketPlace>
            <TaxValues>
              <TaxFactor name="setupfee" value="0.025" />
              <TaxFactor name="transactiontax" value="0.08" />
              <TaxFactor name="smugglersetupfee" value="0.015" />
              <TaxFactor name="smugglertransactiontax" value="0.08" />
              <AbsoluteTax name="minimumtax" value="1" />
            </TaxValues>
            <Settings>
              <Entry name="distancefeefactor" value="0.04" />
              <Entry name="maxdistance" value="10" />
            </Settings>
            <OrderDurations>
              <!--Values the User sees-->
              <Entry durationInHrs="12"/>
              <Entry durationInHrs="24"/>
              <Entry durationInHrs="168"/>
              <Entry durationInHrs="720"/>
            </OrderDurations>
          </MarketPlace>
          <CraftingQualityChances>
            <QualityLevel level="1" weight="689"/>
            <QualityLevel level="2" weight="250"/>
            <QualityLevel level="3" weight="50"/>
            <QualityLevel level="4" weight="10"/>
            <QualityLevel level="5" weight="1"/>
          </CraftingQualityChances>
          <RerollQualityChances>
            <InitialQuality level="1">
              <ResultQuality level="1" weight="0"/>
              <ResultQuality level="2" weight="1600"/>
              <ResultQuality level="3" weight="300"/>
              <ResultQuality level="4" weight="99"/>
              <ResultQuality level="5" weight="1"/>
            </InitialQuality>
            <InitialQuality level="4">
              <ResultQuality level="1" weight="0"/>
              <ResultQuality level="2" weight="0"/>
              <ResultQuality level="3" weight="0"/>
              <ResultQuality level="4" weight="199"/>
              <ResultQuality level="5" weight="1"/>
            </InitialQuality>
          </RerollQualityChances>
          <FameGainFactors itemvaluetofameprogressionfactor="1.5" progressionstarttier="3" />
          <ItemValueToNutrition factor="0.1125" />
          <ActionFocus costreductionconstant="1.00695555005672">
            <CraftingEfficiency bonus="0.59" />
            <CraftingQuality bonus="50" />
          </ActionFocus>
          <DurabilityData>
            <Repair><Items><CostFactors lower="0.0" upper="1" /><Modifier silver="16.5"/></Items></Repair>
            <RerollQuality>
              <Items>
                <CostModifier level="1" silver="4.4"/>
                <CostModifier level="4" silver="27.5"/>
              </Items>
            </RerollQuality>
          </DurabilityData>
        </AO-GameData>
        """;

    public const string CraftingModifiers = """
        <craftingmodifiers>
          <refiningcategory>
            <item category="ore" />
            <item category="wood" />
          </refiningcategory>
          <craftinglocation clusterid="0000">
            <refiningbonus value="0.18" islandvalue="0" />
            <craftingbonus value="0.18" islandvalue="0" />
            <craftingmodifier name="ore" value="0.40" />
            <craftingmodifier name="meat_pig" value="0.10" />
            <craftingmodifier name="mace" value="0.15" />
            <craftingmodifier name="naturestaff" value="0.15" />
            <craftingmodifier name="firestaff" value="0.15" />
            <craftingmodifier name="leather_armor" value="0.15" />
            <craftingmodifier name="cloth_helmet" value="0.15" />
          </craftinglocation>
          <craftinglocation clusterid="3003">
            <refiningbonus value="0.18" islandvalue="0" />
            <craftingbonus value="0.18" islandvalue="0" />
            <craftingmodifier name="gatherergear" value="0.15" />
            <craftingmodifier name="tools" value="0.15" />
            <craftingmodifier name="food" value="0.15" />
            <craftingmodifier name="knuckles" value="0.15" />
          </craftinglocation>
          <craftinglocation clusterid="4300">
            <refiningbonus value="0.15" />
            <craftingbonus value="0.18" />
            <craftingmodifier name="sword" value="0.15" />
          </craftinglocation>
          <craftinglocation continent="OUTLANDS" biome="SWAMP" clusterquality="Q1">
            <refiningbonus value="0.15" />
            <craftingmodifier name="mace" value="0.01" />
          </craftinglocation>
          <craftinglocation continent="OUTLANDS" biome="SWAMP" clusterquality="Q2">
            <refiningbonus value="0.15" />
            <craftingmodifier name="mace" value="0.06" />
          </craftinglocation>
          <craftinglocation continent="OUTLANDS">
            <craftingmodifier name="spear" value="0.02" />
          </craftinglocation>
          <craftinglocation clusterid="TNL-001">
            <refiningbonus value="0.10" />
            <craftingmodifier name="wood" value="0.10" />
            <craftingmodifier name="bow" value="0.01" />
          </craftinglocation>
          <craftinglocation clusterid="TNL-002">
            <refiningbonus value="0.10" />
            <craftingmodifier name="bow" value="0.01" />
          </craftinglocation>
        </craftingmodifiers>
        """;

    public const string World = """
        [
        { "Index": "0000", "UniqueName": "Thetford" },
        { "Index": "0007", "UniqueName": "Thetford Market" },
        { "Index": "3003", "UniqueName": "Caerleon" },
        { "Index": "3005", "UniqueName": "Caerleon Market" },
        { "Index": "4300", "UniqueName": "Arthur's Rest" }
        ]
        """;

    public const string Localization = """
        <?xml version="1.0"?>
        <tmx version="1.4">
          <body>
            <tu tuid="@MARKETPLACEGUI_ROLLOUT_SHOPSUBCATEGORY_MACE">
              <tuv xml:lang="EN-US"><seg>Maces</seg></tuv>
              <tuv xml:lang="DE-DE"><seg>Streitkolben</seg></tuv>
            </tu>
            <tu tuid="@MARKETPLACEGUI_ROLLOUT_SHOPCATEGORY_TOOLS">
              <tuv xml:lang="EN-US"><seg>Tools</seg></tuv>
            </tu>
            <tu tuid="@MARKETPLACEGUI_ROLLOUT_SHOPSUBCATEGORY_KNUCKLES">
              <tuv xml:lang="EN-US"><seg>War Gloves</seg></tuv>
            </tu>
          </body>
        </tmx>
        """;

    public const string Items = """
        <?xml version="1.0" encoding="utf-8"?>
        <items xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:noNamespaceSchemaLocation="items.xsd">
          <shopcategories>
            <shopcategory id="weapons" value="1000000"><shopsubcategory id="mace" value="10000" /></shopcategory>
          </shopcategories>
          <!-- a comment between items -->
          <weapon uniquename="T4_MAIN_MACE" shopcategory="melee" shopsubcategory1="mace" craftingcategory="mace">
            <craftingrequirements silver="0" craftingfocus="1286"><craftresource uniquename="T4_METALBAR" count="16" /></craftingrequirements>
          </weapon>
          <equipmentitem uniquename="T4_BAG_INSIGHT" shopcategory="accessories" shopsubcategory1="bag">
            <craftingrequirements><craftresource uniquename="T4_CLOTH" count="8" /></craftingrequirements>
          </equipmentitem>
          <equipmentitem uniquename="UNIQUE_HELMET_VANITY" shopcategory="vanity" shopsubcategory1="helmet">
            <craftingrequirements />
          </equipmentitem>
          <simpleitem uniquename="T4_METALBAR" shopcategory="resources" shopsubcategory1="metalbar" itemvalue="16" />
        </items>
        """;

    public const string Hideouts = """
        <hideouts>
          <powerlevels>
            <powerlevel level="2" powerpointspool="1650" generalistcraftingbonus="0.06" specialistcraftingbonus="0.0375" />
            <powerlevel level="1" powerpointspool="800" />
          </powerlevels>
        </hideouts>
        """;

    /// <summary>Writes the whole dump (with manifest) to <paramref name="relativeDirectory"/> and returns its full path.</summary>
    public static string WriteTo(TempDirectory root, string relativeDirectory, bool withLocalization = true)
    {
        root.Write(Path.Combine(relativeDirectory, "manifest.json"), Manifest);
        root.Write(Path.Combine(relativeDirectory, "gamedata.xml"), GameData);
        root.Write(Path.Combine(relativeDirectory, "craftingmodifiers.xml"), CraftingModifiers);
        root.Write(Path.Combine(relativeDirectory, "formatted", "world.json"), World);
        root.Write(Path.Combine(relativeDirectory, "items.xml"), Items);
        root.Write(Path.Combine(relativeDirectory, "hideouts.xml"), Hideouts);
        if (withLocalization)
        {
            root.Write(Path.Combine(relativeDirectory, "localization.xml"), Localization);
        }

        return root.Combine(relativeDirectory);
    }
}

using Albion.Trader.Research.Dumps;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.Dumps;

public sealed class LocalizationReaderTests
{
    private const string Mace = "@MARKETPLACEGUI_ROLLOUT_SHOPSUBCATEGORY_MACE";
    private const string Tools = "@MARKETPLACEGUI_ROLLOUT_SHOPCATEGORY_TOOLS";

    [Fact]
    public void Returns_the_english_text_of_the_requested_keys_only()
    {
        var texts = LocalizationReader.Read(new StringReader(DumpFixtures.Localization), new HashSet<string> { Mace, Tools });

        texts.Count.ShouldBe(2);
        texts[Mace].ShouldBe("Maces");
        texts[Tools].ShouldBe("Tools");
    }

    [Fact]
    public void Reads_another_language_whatever_the_case_of_its_code() =>
        LocalizationReader.Read(new StringReader(DumpFixtures.Localization), new HashSet<string> { Mace }, "de-de")[Mace]
            .ShouldBe("Streitkolben");

    [Fact]
    public void Leaves_out_keys_that_are_missing_or_have_no_text_in_the_language()
    {
        const string xml = """
            <tmx><body>
              <tu><tuv xml:lang="EN-US"><seg>no key</seg></tuv></tu>
              <tu tuid="A"><tuv xml:lang="FR-FR"><seg>français</seg></tuv></tu>
              <tu tuid="B"><tuv xml:lang="EN-US"></tuv><tuv xml:lang="EN-US"><seg>second</seg></tuv></tu>
              <tu tuid="C"><tuv xml:lang="EN-US"><note /></tuv></tu>
            </body></tmx>
            """;

        var texts = LocalizationReader.Read(new StringReader(xml), new HashSet<string> { "A", "B", "C", "D" });

        texts.Keys.ShouldBe(["B"]);
        texts["B"].ShouldBe("second");
    }

    [Fact]
    public void Stops_reading_once_every_key_is_found()
    {
        // The broken tail would throw if the reader went on after the last key it needed.
        const string xml = """<tmx><body><tu tuid="A"><tuv xml:lang="EN-US"><seg>a</seg></tuv></tu><tu tuid="B"><broken""";

        LocalizationReader.Read(new StringReader(xml), new HashSet<string> { "A" })["A"].ShouldBe("a");
    }
}

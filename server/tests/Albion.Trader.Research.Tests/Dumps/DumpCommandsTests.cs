using Albion.Trader.Research.Cli;
using Albion.Trader.Research.Dumps;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.Dumps;

public sealed class DumpCommandsTests : IDisposable
{
    private readonly TestHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task GameConstants_writes_markdown_to_stdout()
    {
        var dump = DumpFixtures.WriteTo(_harness.Data, "dumps/" + DumpFixtures.Sha);

        (await _harness.RunAsync("game-constants", "--dump", dump)).ShouldBe(ResearchCli.Ok);

        _harness.Out.ToString().ShouldStartWith("# Game constants from the dumps");
        _harness.Out.ToString().ShouldContain(DumpFixtures.Sha);
    }

    [Fact]
    public async Task GameConstants_writes_to_a_file_creating_its_folder()
    {
        DumpFixtures.WriteTo(_harness.Data, "dumps/" + DumpFixtures.Sha);
        var output = _harness.Data.Combine("reference", "nested", "09-game-constants.md");

        (await _harness.RunAsync("game-constants", "--out", output)).ShouldBe(ResearchCli.Ok);

        (await File.ReadAllTextAsync(output, TestContext.Current.CancellationToken)).ShouldContain("| Setup fee, buy and sell orders | 2.5% |");
        _harness.Out.ToString().Trim().ShouldBe($"Wrote {output}");
    }

    [Fact]
    public async Task CityBonuses_uses_the_newest_dump_and_labels_categories_in_english()
    {
        DumpFixtures.WriteTo(_harness.Data, "dumps/" + DumpFixtures.Sha);

        (await _harness.RunAsync("city-bonuses")).ShouldBe(ResearchCli.Ok);

        var md = _harness.Out.ToString();
        md.ShouldStartWith("# Production bonuses by location");
        md.ShouldContain($"`{DumpFixtures.Sha}` (committed {DumpFixtures.CommittedAt})");
        md.ShouldContain("| Thetford | refining, bonus resource | 0.58 | 36.7% | 1.17 | 53.9% |");
        md.ShouldContain("| `knuckles` | War Gloves | 0 | Caerleon +0.15 |");
        md.ShouldContain("| `tools` | Tools | 0 | Caerleon +0.15 |");
    }

    [Fact]
    public async Task CityBonuses_needs_the_localization_file()
    {
        var dump = DumpFixtures.WriteTo(_harness.Data, "dump", withLocalization: false);

        (await _harness.RunAsync("city-bonuses", "--dump", dump)).ShouldBe(ResearchCli.UsageError);

        _harness.Error.ToString().ShouldContain("has no 'localization.xml'");
    }

    [Theory]
    [InlineData("city-bonuses", "craftingmodifiers.xml", "<craftingmodifiers>")]
    [InlineData("city-bonuses", "formatted/world.json", "[{")]
    [InlineData("game-constants", "gamedata.xml", "<AO-GameData />")]
    public async Task Broken_dump_files_are_reported_as_errors(string command, string file, string content)
    {
        var dump = DumpFixtures.WriteTo(_harness.Data, "dump");
        _harness.Data.Write(Path.Combine("dump", file), content);

        (await _harness.RunAsync(command, "--dump", dump)).ShouldBe(ResearchCli.Failed);

        _harness.Error.ToString().ShouldStartWith("Error: ");
    }

    [Theory]
    [InlineData("folder")]
    [InlineData("under-a-file")]
    [InlineData("drive-root")]
    public async Task An_output_path_that_cannot_be_written_is_an_error(string kind)
    {
        var dump = DumpFixtures.WriteTo(_harness.Data, "dump");
        var output = kind switch
        {
            "folder" => _harness.Data.Path,
            "under-a-file" => Path.Combine(_harness.Data.Write("blocker", "x"), "report.md"),
            _ => Path.GetPathRoot(_harness.Data.Path)!,
        };

        (await _harness.RunAsync("game-constants", "--dump", dump, "--out", output)).ShouldBe(ResearchCli.Failed);

        _harness.Error.ToString().ShouldStartWith("Error: ");
    }

    [Fact]
    public async Task Unknown_options_are_usage_errors() =>
        (await _harness.RunAsync("city-bonuses", "--dumps", "x")).ShouldBe(ResearchCli.UsageError);

    [Fact]
    public void CategoryLabels_prefers_the_subcategory_name_then_the_category_name_then_the_key()
    {
        const string localization = """
            <tmx><body>
              <tu tuid="@MARKETPLACEGUI_ROLLOUT_SHOPSUBCATEGORY_BAG"><tuv xml:lang="EN-US"><seg>Bags</seg></tuv></tu>
              <tu tuid="@MARKETPLACEGUI_ROLLOUT_SHOPCATEGORY_BAG"><tuv xml:lang="EN-US"><seg>Accessories</seg></tuv></tu>
              <tu tuid="@MARKETPLACEGUI_ROLLOUT_SHOPCATEGORY_TOOLS"><tuv xml:lang="EN-US"><seg>Tools</seg></tuv></tu>
            </body></tmx>
            """;

        var labels = DumpCommands.CategoryLabels(["bag", "tools", "plate_helmet"], new StringReader(localization));

        labels["bag"].ShouldBe("Bags");
        labels["tools"].ShouldBe("Tools");
        labels["plate_helmet"].ShouldBe("plate_helmet");
    }
}

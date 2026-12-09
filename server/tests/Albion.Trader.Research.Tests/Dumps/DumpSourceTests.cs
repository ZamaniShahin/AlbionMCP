using Albion.Trader.Research.Cli;
using Albion.Trader.Research.Dumps;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.Dumps;

public sealed class DumpSourceTests : IDisposable
{
    private readonly TempDirectory _data = new();

    public void Dispose() => _data.Dispose();

    [Fact]
    public void Reads_the_commit_from_the_manifest()
    {
        var directory = DumpFixtures.WriteTo(_data, "anywhere");

        DumpSource.Resolve(directory, _data.Path).ShouldBe(new DumpSource(directory, DumpFixtures.Sha, DumpFixtures.CommittedAt));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "sha": 42, "committedAt": null }""")]
    public void Falls_back_to_the_folder_name_when_the_manifest_lacks_the_commit(string manifest)
    {
        _data.Write("dumps/feedbeef/manifest.json", manifest);

        var source = DumpSource.Resolve(_data.Combine("dumps", "feedbeef") + Path.DirectorySeparatorChar, _data.Path);

        source.Sha.ShouldBe("feedbeef");
        source.CommittedAt.ShouldBeNull();
    }

    [Fact]
    public void Uses_the_folder_name_when_there_is_no_manifest()
    {
        _data.Write("dumps/cafe/items.xml", "<items />");

        DumpSource.Resolve(_data.Combine("dumps", "cafe") + Path.DirectorySeparatorChar, _data.Path).Sha.ShouldBe("cafe");
    }

    [Fact]
    public void Without_an_explicit_directory_takes_the_newest_download()
    {
        _data.Write("dumps/older/items.xml", "<items />");
        _data.Write("dumps/newer/items.xml", "<items />");
        Directory.SetLastWriteTimeUtc(_data.Combine("dumps", "older"), new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc));
        Directory.SetLastWriteTimeUtc(_data.Combine("dumps", "newer"), new DateTime(2026, 11, 26, 0, 0, 0, DateTimeKind.Utc));

        DumpSource.Resolve(null, _data.Path).Sha.ShouldBe("newer");
    }

    [Fact]
    public void Without_any_download_explains_how_to_get_one()
    {
        Should.Throw<CliUsageException>(() => DumpSource.Resolve(null, _data.Path)).Message.ShouldContain("No dumps found");

        Directory.CreateDirectory(_data.Combine("dumps"));
        Should.Throw<CliUsageException>(() => DumpSource.Resolve(null, _data.Path)).Message.ShouldContain("Run scripts/fetch-dumps.ps1 or pass --dump");
    }

    [Fact]
    public void An_explicit_directory_must_exist() =>
        Should.Throw<CliUsageException>(() => DumpSource.Resolve(_data.Combine("missing"), _data.Path)).Message.ShouldContain("does not exist");

    [Fact]
    public async Task Opens_files_of_the_dump_or_names_the_missing_one()
    {
        var source = DumpSource.Resolve(DumpFixtures.WriteTo(_data, "dump", withLocalization: false), _data.Path);

        using (var reader = source.OpenText("hideouts.xml"))
        {
            (await reader.ReadToEndAsync(TestContext.Current.CancellationToken)).ShouldBe(DumpFixtures.Hideouts);
        }

        using (var stream = source.OpenRead("formatted/world.json"))
        {
            stream.Length.ShouldBePositive();
        }

        Should.Throw<CliUsageException>(() => source.OpenText("localization.xml")).Message.ShouldContain("-IncludeLocalization");
        Should.Throw<CliUsageException>(() => source.OpenRead("formatted/missing.json")).Message.ShouldContain("has no 'formatted/missing.json'");
    }
}

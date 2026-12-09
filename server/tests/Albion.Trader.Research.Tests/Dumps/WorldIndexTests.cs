using System.Text;
using System.Text.Json;
using Albion.Trader.Research.Dumps;
using Albion.Trader.Research.Tests.Support;

namespace Albion.Trader.Research.Tests.Dumps;

public sealed class WorldIndexTests
{
    [Fact]
    public void Maps_cluster_ids_to_names_and_zones_to_their_market()
    {
        var world = Read(DumpFixtures.World);

        world.NameOf("0000").ShouldBe("Thetford");
        world.NameOf("9999").ShouldBeNull();
        world.MarketOf("Thetford").ShouldBe("0007");
        world.MarketOf("Caerleon").ShouldBe("3005");
        world.MarketOf("Arthur's Rest").ShouldBeNull();
    }

    [Fact]
    public void Keeps_the_first_entry_when_an_index_or_name_repeats()
    {
        var world = Read("""[{"Index":"A","UniqueName":"First"},{"Index":"A","UniqueName":"Second"},{"Index":"B","UniqueName":"First Market"},{"Index":"C","UniqueName":"First Market"}]""");

        world.NameOf("A").ShouldBe("First");
        world.MarketOf("First").ShouldBe("B");
    }

    [Theory]
    [InlineData("""{"Index":"0000"}""", "world.json must be a JSON array.")]
    [InlineData("""[{"UniqueName":"Thetford"}]""", "missing the string property 'Index'")]
    [InlineData("""[{"Index":0,"UniqueName":"Thetford"}]""", "missing the string property 'Index'")]
    [InlineData("""[{"Index":"0000"}]""", "missing the string property 'UniqueName'")]
    public void Rejects_a_file_of_another_shape(string json, string message) =>
        Should.Throw<InvalidDataException>(() => Read(json)).Message.ShouldContain(message);

    [Fact]
    public void Malformed_json_is_a_json_error() =>
        Should.Throw<JsonException>(() => Read("[{"));

    private static WorldIndex Read(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return WorldIndex.Read(stream);
    }
}

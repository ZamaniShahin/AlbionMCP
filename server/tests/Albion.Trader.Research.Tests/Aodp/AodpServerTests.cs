using Albion.Trader.Research.Aodp;
using Albion.Trader.Research.Cli;

namespace Albion.Trader.Research.Tests.Aodp;

public sealed class AodpServerTests
{
    [Theory]
    [InlineData("europe", "europe")]
    [InlineData("EU", "europe")]
    [InlineData(" west ", "west")]
    [InlineData("Americas", "west")]
    [InlineData("east", "east")]
    [InlineData("asia", "east")]
    public void Parse_accepts_names_and_aliases(string text, string expected) =>
        AodpServer.Parse(text).Name.ShouldBe(expected);

    [Fact]
    public void Parse_rejects_an_unknown_server() =>
        Should.Throw<CliUsageException>(() => AodpServer.Parse("moon")).Message.ShouldContain("moon");

    [Theory]
    [InlineData("west", 4222, "west.albion-online-data.com")]
    [InlineData("east", 24222, "east.albion-online-data.com")]
    [InlineData("europe", 34222, "europe.albion-online-data.com")]
    public void Each_server_has_the_documented_port_and_host(string name, int port, string host)
    {
        var server = AodpServer.Parse(name);

        server.NatsPort.ShouldBe(port);
        server.NatsUrl.ShouldBe($"nats://nats.albion-online-data.com:{port}");
        server.RestBaseUri.ShouldBe(new Uri($"https://{host}/"));
    }

    [Fact]
    public void All_lists_the_three_regions() =>
        AodpServer.All.Select(s => s.Name).ShouldBe(["west", "east", "europe"]);
}

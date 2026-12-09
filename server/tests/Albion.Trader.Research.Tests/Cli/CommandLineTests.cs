using Albion.Trader.Research.Cli;

namespace Albion.Trader.Research.Tests.Cli;

public sealed class CommandLineTests
{
    [Fact]
    public void Parse_reads_the_command_options_and_flags()
    {
        var command = CommandLine.Parse(["run", "--name", "value", "--flag", "--Other", "x"]);

        command.Command.ShouldBe("run");
        command.GetString("name").ShouldBe("value");
        command.GetString("other").ShouldBe("x");
        command.HasFlag("flag").ShouldBeTrue();
        command.HasFlag("absent").ShouldBeFalse();
        command.GetString("absent").ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("--name value")]
    public void Parse_requires_a_command_first(string commandLine) =>
        Should.Throw<CliUsageException>(() => CommandLine.Parse(commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries)))
            .Message.ShouldBe("Missing command.");

    [Theory]
    [InlineData("stray")]
    [InlineData("--")]
    public void Parse_rejects_arguments_that_are_not_options(string token) =>
        Should.Throw<CliUsageException>(() => CommandLine.Parse(["run", token])).Message.ShouldContain(token);

    [Fact]
    public void Parse_rejects_a_repeated_option_whatever_its_case() =>
        Should.Throw<CliUsageException>(() => CommandLine.Parse(["run", "--out", "a", "--OUT", "b"]))
            .Message.ShouldContain("more than once");

    [Fact]
    public void EnsureOnly_accepts_known_options_and_rejects_typos()
    {
        var command = CommandLine.Parse(["run", "--minutes", "3", "--minuts", "4"]);

        Should.NotThrow(() => CommandLine.Parse(["run", "--minutes", "3"]).EnsureOnly("minutes"));
        Should.Throw<CliUsageException>(() => command.EnsureOnly("minutes")).Message.ShouldContain("--minuts");
    }

    [Fact]
    public void HasFlag_rejects_a_value() =>
        Should.Throw<CliUsageException>(() => CommandLine.Parse(["run", "--flag", "yes"]).HasFlag("flag"))
            .Message.ShouldContain("does not take a value");

    [Fact]
    public void GetString_rejects_an_option_without_value() =>
        Should.Throw<CliUsageException>(() => CommandLine.Parse(["run", "--out"]).GetString("out"))
            .Message.ShouldContain("needs a value");

    [Fact]
    public void GetRequiredString_returns_the_value_or_reports_the_missing_option()
    {
        CommandLine.Parse(["run", "--out", "x"]).GetRequiredString("out").ShouldBe("x");
        Should.Throw<CliUsageException>(() => CommandLine.Parse(["run"]).GetRequiredString("out"))
            .Message.ShouldContain("Missing required option '--out'");
    }

    [Theory]
    [InlineData(null, 7)]
    [InlineData("12", 12)]
    public void GetPositiveInt_parses_or_defaults(string? text, int expected)
    {
        string[] args = text is null ? ["run"] : ["run", "--n", text];
        CommandLine.Parse(args).GetPositiveInt("n", 7).ShouldBe(expected);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("1.5")]
    [InlineData("lots")]
    public void GetPositiveInt_rejects_anything_but_a_positive_whole_number(string text) =>
        Should.Throw<CliUsageException>(() => CommandLine.Parse(["run", "--n", text]).GetPositiveInt("n", 1));

    [Theory]
    [InlineData(null, 12.0)]
    [InlineData("0.5", 0.5)]
    [InlineData("3", 3.0)]
    public void GetPositiveDouble_parses_with_the_invariant_culture_or_defaults(string? text, double expected)
    {
        string[] args = text is null ? ["run"] : ["run", "--minutes", text];
        CommandLine.Parse(args).GetPositiveDouble("minutes", 12).ShouldBe(expected);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1,5")]
    [InlineData("soon")]
    public void GetPositiveDouble_rejects_zero_and_non_numbers(string text) =>
        Should.Throw<CliUsageException>(() => CommandLine.Parse(["run", "--minutes", text]).GetPositiveDouble("minutes", 1));

    [Fact]
    public void GetList_splits_trims_and_drops_empty_entries()
    {
        CommandLine.Parse(["run", "--servers", " europe, ,west "]).GetList("servers", []).ShouldBe(["europe", "west"]);
        CommandLine.Parse(["run"]).GetList("servers", ["east"]).ShouldBe(["east"]);
    }

    [Fact]
    public void GetList_rejects_a_list_with_no_entries() =>
        Should.Throw<CliUsageException>(() => CommandLine.Parse(["run", "--servers", " , "]).GetList("servers", []))
            .Message.ShouldContain("at least one value");

    [Fact]
    public void CliUsageException_supports_the_standard_constructors()
    {
        new CliUsageException().Message.ShouldNotBeNullOrEmpty();
        var inner = new InvalidOperationException("inner");
        new CliUsageException("outer", inner).InnerException.ShouldBe(inner);
    }
}

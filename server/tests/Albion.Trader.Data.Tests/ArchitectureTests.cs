using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Albion.Trader.Data.Tests;

/// <summary>
/// Guards the layering of HANDOFF.md 6.1/6.3: Data sits on Core and below the two hosts, so it must never
/// reference the MCP server or the Collector (that would make a host's types part of the data layer), nor the
/// Phase 0 research tool.
/// </summary>
public sealed class ArchitectureTests
{
    private static readonly string[] Forbidden = ["Albion.Trader.Mcp", "Albion.Trader.Collector", "Albion.Trader.Research"];

    [Fact]
    public void Data_never_references_a_host_or_the_research_tool() =>
        ReferencedAssemblies(BuildOutput.Of("Albion.Trader.Data")).ShouldAllBe(name => !Forbidden.Contains(name));

    private static string[] ReferencedAssemblies(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        return reader.AssemblyReferences
            .Select(handle => reader.GetString(reader.GetAssemblyReference(handle).Name))
            .ToArray();
    }
}

/// <summary>The product assembly as its own project built it (see the Core.Tests twin for why not the local copy).</summary>
internal static class BuildOutput
{
    public static string Of(string project)
    {
        var testOutput = new DirectoryInfo(AppContext.BaseDirectory);
        var configuration = testOutput.Parent!;
        var server = configuration.Parent!.Parent!.Parent!.Parent!;
        return Path.Combine(server.FullName, "src", project, "bin", configuration.Name, testOutput.Name, project + ".dll");
    }
}

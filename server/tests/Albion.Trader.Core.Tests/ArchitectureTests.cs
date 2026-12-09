using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Albion.Trader.Core.Tests;

/// <summary>
/// Guards HANDOFF.md 6.3: Core is the pure domain. It may use the base class library only (no packages,
/// no DI container, no other Albion.Trader assembly) and never touches files, the network, the console,
/// the process environment or the wall clock; time reaches it through <see cref="TimeProvider"/>.
/// The checks read the compiled assembly's metadata, so they hold however the source is written.
/// </summary>
public sealed class ArchitectureTests
{
    private static readonly string[] ForbiddenNamespaces = ["System.IO", "System.Net", "System.Data", "Microsoft.Extensions"];

    private static readonly string[] ForbiddenTypes = ["System.Console", "System.Environment", "System.Diagnostics.Process"];

    private static readonly string[] ForbiddenMembers =
    [
        "System.DateTime::get_Now",
        "System.DateTime::get_UtcNow",
        "System.DateTime::get_Today",
        "System.DateTimeOffset::get_Now",
        "System.DateTimeOffset::get_UtcNow",
    ];

    private static readonly AssemblyMetadata Core = AssemblyMetadata.Read(BuildOutput.Of("Albion.Trader.Core"));

    [Fact]
    public void Core_depends_on_the_base_class_library_only() =>
        Core.AssemblyReferences.ShouldAllBe(name => name.StartsWith("System.", StringComparison.Ordinal) || name == "netstandard");

    [Fact]
    public void Core_uses_no_io_console_environment_or_process_types() =>
        Core.TypeReferences.ShouldAllBe(type =>
            !ForbiddenTypes.Contains(type) &&
            !ForbiddenNamespaces.Any(ns => type.StartsWith(ns + ".", StringComparison.Ordinal)));

    [Fact]
    public void Core_never_reads_the_wall_clock() =>
        Core.MemberReferences.ShouldAllBe(member => !ForbiddenMembers.Contains(member));

    private sealed record AssemblyMetadata(
        IReadOnlyList<string> AssemblyReferences,
        IReadOnlyList<string> TypeReferences,
        IReadOnlyList<string> MemberReferences)
    {
        public static AssemblyMetadata Read(string path)
        {
            using var stream = File.OpenRead(path);
            using var pe = new PEReader(stream);
            var reader = pe.GetMetadataReader();

            var assemblies = reader.AssemblyReferences
                .Select(handle => reader.GetString(reader.GetAssemblyReference(handle).Name))
                .ToArray();
            var types = reader.TypeReferences
                .Select(handle => TypeName(reader, handle))
                .ToArray();
            var members = reader.MemberReferences
                .Select(reader.GetMemberReference)
                .Where(member => member.Parent.Kind == HandleKind.TypeReference)
                .Select(member => $"{TypeName(reader, (TypeReferenceHandle)member.Parent)}::{reader.GetString(member.Name)}")
                .ToArray();
            return new AssemblyMetadata(assemblies, types, members);
        }

        private static string TypeName(MetadataReader reader, TypeReferenceHandle handle)
        {
            var type = reader.GetTypeReference(handle);
            return $"{reader.GetString(type.Namespace)}.{reader.GetString(type.Name)}";
        }
    }
}

/// <summary>
/// The product assembly as its own project built it. The copy next to the tests is rewritten by coverlet
/// during a coverage run (its hit tracker uses file IO), so architecture checks must not read that one.
/// </summary>
internal static class BuildOutput
{
    public static string Of(string project)
    {
        // <server>/tests/<test project>/bin/<configuration>/<tfm>/ → <server>/src/<project>/bin/<configuration>/<tfm>/
        var testOutput = new DirectoryInfo(AppContext.BaseDirectory);
        var configuration = testOutput.Parent!;
        var server = configuration.Parent!.Parent!.Parent!.Parent!;
        return Path.Combine(server.FullName, "src", project, "bin", configuration.Name, testOutput.Name, project + ".dll");
    }
}

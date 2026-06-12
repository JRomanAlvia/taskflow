using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using FluentAssertions;

namespace TaskFlow.Domain.Tests;

public class ArchitectureTests
{
    [Fact]
    public void Domain_references_nothing_beyond_the_base_class_library()
    {
        var references = GetReferencedAssemblyNames("TaskFlow.Domain.dll");

        references.Should().OnlyContain(
            name => name.StartsWith("System") || name == "netstandard",
            "the Domain layer must not depend on any other layer or external package");
    }

    /// <summary>
    /// Reads the AssemblyRef metadata table from the compiled assembly in the test output
    /// directory. The file is parsed as plain bytes and never loaded for execution, so
    /// Windows App Control policies (which intermittently block Assembly.Load of freshly
    /// built unsigned DLLs) do not apply.
    /// </summary>
    private static IReadOnlyList<string> GetReferencedAssemblyNames(string assemblyFileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, assemblyFileName);
        using var stream = File.OpenRead(path);
        using var peReader = new PEReader(stream);
        var metadata = peReader.GetMetadataReader();

        return metadata.AssemblyReferences
            .Select(handle => metadata.GetString(metadata.GetAssemblyReference(handle).Name))
            .ToList();
    }
}

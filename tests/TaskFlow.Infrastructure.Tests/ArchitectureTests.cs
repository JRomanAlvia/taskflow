using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using FluentAssertions;

namespace TaskFlow.Infrastructure.Tests;

public class ArchitectureTests
{
    private static readonly string[] ForbiddenReferences =
    [
        "TaskFlow.Web",
        "Microsoft.EntityFrameworkCore",
        "Dapper",
        "MediatR"
    ];

    [Fact]
    public void Infrastructure_does_not_reference_web_or_prohibited_data_access_libraries()
    {
        var references = GetReferencedAssemblyNames("TaskFlow.Infrastructure.dll");

        references.Should().NotContain(
            name => ForbiddenReferences.Any(forbidden => name.StartsWith(forbidden)),
            "Infrastructure depends inward only and uses raw Npgsql for data access");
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

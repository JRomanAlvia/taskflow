using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using FluentAssertions;

namespace TaskFlow.Application.Tests;

public class ArchitectureTests
{
    private static readonly string[] ForbiddenReferences =
    [
        "TaskFlow.Infrastructure",
        "TaskFlow.Web",
        "Microsoft.AspNetCore",
        "Microsoft.EntityFrameworkCore",
        "Dapper",
        "MediatR",
        "Npgsql"
    ];

    [Fact]
    public void Application_does_not_reference_infrastructure_or_web_frameworks()
    {
        var references = GetReferencedAssemblyNames("TaskFlow.Application.dll");

        references.Should().NotContain(
            name => ForbiddenReferences.Any(forbidden => name.StartsWith(forbidden)),
            "the Application layer depends only on Domain and its own port interfaces");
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

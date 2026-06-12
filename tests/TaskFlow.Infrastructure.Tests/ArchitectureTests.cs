using System.Reflection;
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
        var references = Assembly.Load("TaskFlow.Infrastructure").GetReferencedAssemblies();

        references.Should().NotContain(
            reference => ForbiddenReferences.Any(forbidden => reference.Name!.StartsWith(forbidden)),
            "Infrastructure depends inward only and uses raw Npgsql for data access");
    }
}

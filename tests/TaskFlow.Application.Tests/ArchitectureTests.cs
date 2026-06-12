using System.Reflection;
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
        var references = Assembly.Load("TaskFlow.Application").GetReferencedAssemblies();

        references.Should().NotContain(
            reference => ForbiddenReferences.Any(forbidden => reference.Name!.StartsWith(forbidden)),
            "the Application layer depends only on Domain and its own port interfaces");
    }
}

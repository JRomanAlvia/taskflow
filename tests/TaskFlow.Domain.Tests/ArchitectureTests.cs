using System.Reflection;
using FluentAssertions;

namespace TaskFlow.Domain.Tests;

public class ArchitectureTests
{
    [Fact]
    public void Domain_references_nothing_beyond_the_base_class_library()
    {
        var references = Assembly.Load("TaskFlow.Domain").GetReferencedAssemblies();

        references.Should().OnlyContain(
            reference => reference.Name!.StartsWith("System") || reference.Name == "netstandard",
            "the Domain layer must not depend on any other layer or external package");
    }
}

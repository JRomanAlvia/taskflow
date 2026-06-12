using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskFlow.Web.Tests;

public class WebHostSmokeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public WebHostSmokeTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Host_boots_and_root_endpoint_responds_with_success()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/");

        response.IsSuccessStatusCode.Should().BeTrue("the API host must build and serve requests");
    }
}

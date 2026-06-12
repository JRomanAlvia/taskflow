using System.Net;
using FluentAssertions;

namespace TaskFlow.Web.Tests;

public sealed class WebHostSmokeTests : IDisposable
{
    private readonly TaskFlowApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Host_boots_and_enforces_authentication_on_the_api()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/tasks");

        response.StatusCode.Should().Be(
            HttpStatusCode.Unauthorized,
            "the host must boot, route to the Tasks API, and challenge anonymous callers");
    }

    [Fact]
    public async Task Cors_preflight_allows_the_configured_frontend_origin()
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", "http://localhost:4200");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await client.SendAsync(request);

        response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins)
            .Should().BeTrue("the named CORS policy must allow the Angular dev origin");
        origins.Should().ContainSingle().Which.Should().Be("http://localhost:4200");
    }
}

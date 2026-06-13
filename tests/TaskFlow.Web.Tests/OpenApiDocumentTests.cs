using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace TaskFlow.Web.Tests;

/// <summary>
/// Exercises the OpenAPI document served at /openapi/v1.json: it must be reachable, document the
/// real controller endpoints, and carry the JWT bearer security scheme produced by the document
/// transformer (proof the transformer actually ran). The Scalar HTML shell is not asserted here —
/// it is third-party UI markup and would couple the test to package internals.
/// </summary>
public sealed class OpenApiDocumentTests : IDisposable
{
    private readonly TaskFlowApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task OpenApi_document_is_served_and_describes_the_api_with_a_jwt_bearer_scheme()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK, "the spec must be reachable for the API explorer");
        var doc = await response.Content.ReadFromJsonAsync<JsonElement>();

        var paths = doc.GetProperty("paths");
        paths.TryGetProperty("/api/auth/login", out _).Should().BeTrue("the auth endpoints must be documented");
        paths.TryGetProperty("/api/tasks", out _).Should().BeTrue("the tasks endpoints must be documented");
        paths.TryGetProperty("/api/tasks/{id}", out _).Should().BeTrue("the per-task endpoints must be documented");

        var scheme = doc.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        scheme.GetProperty("type").GetString().Should().Be("http");
        scheme.GetProperty("scheme").GetString().Should().Be("bearer");
        scheme.GetProperty("bearerFormat").GetString().Should().Be("JWT");

        var requirementNames = doc.GetProperty("security")
            .EnumerateArray()
            .SelectMany(req => req.EnumerateObject().Select(p => p.Name));
        requirementNames.Should().Contain("Bearer",
            "the transformer must apply the bearer requirement so Scalar offers an Authorize input");
    }

    [Fact]
    public async Task Protected_operation_keeps_the_bearer_requirement_while_public_operation_is_open()
    {
        using var client = _factory.CreateClient();

        var doc = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        // The document-level requirement is the global lock that protected operations inherit.
        doc.GetProperty("security")
            .EnumerateArray()
            .SelectMany(req => req.EnumerateObject().Select(p => p.Name))
            .Should().Contain("Bearer", "the document carries the global Bearer requirement");

        var paths = doc.GetProperty("paths");

        // Protected: GET /api/tasks declares NO operation-level security, so it inherits the
        // document-level Bearer requirement and Scalar renders the lock. An explicit empty list
        // here would cancel it — which is exactly what the public endpoints below do.
        var listTasks = paths.GetProperty("/api/tasks").GetProperty("get");
        listTasks.TryGetProperty("security", out _).Should().BeFalse(
            "a protected operation has no per-operation override and inherits the global Bearer requirement");

        // Public: POST /api/auth/login must override the document requirement with an empty list, so
        // the spec does not claim a token is needed (the README walkthrough calls it with none).
        var login = paths.GetProperty("/api/auth/login").GetProperty("post");
        login.TryGetProperty("security", out var publicSecurity).Should().BeTrue(
            "the anonymous operation must declare empty security to cancel the document-level requirement");
        publicSecurity.GetArrayLength().Should().Be(0, "login is public and must carry no security requirement");

        // POST /api/auth/register is likewise anonymous and must be open.
        var register = paths.GetProperty("/api/auth/register").GetProperty("post");
        register.TryGetProperty("security", out var registerSecurity).Should().BeTrue();
        registerSecurity.GetArrayLength().Should().Be(0, "register is public and must carry no security requirement");
    }

    [Fact]
    public async Task Operations_expose_the_controller_xml_summaries()
    {
        using var client = _factory.CreateClient();

        var doc = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = doc.GetProperty("paths");

        // Proof that GenerateDocumentationFile is on and the XML <summary> comments reach the spec.
        var login = paths.GetProperty("/api/auth/login").GetProperty("post");
        login.TryGetProperty("summary", out var loginSummary).Should().BeTrue("the login action has an XML summary");
        loginSummary.GetString().Should().NotBeNullOrWhiteSpace()
            .And.Contain("JWT", "the login summary describes returning a JWT");

        var listTasks = paths.GetProperty("/api/tasks").GetProperty("get");
        listTasks.TryGetProperty("summary", out var listSummary).Should().BeTrue("the list-tasks action has an XML summary");
        listSummary.GetString().Should().NotBeNullOrWhiteSpace()
            .And.Contain("task", "the list summary describes listing tasks");
    }
}

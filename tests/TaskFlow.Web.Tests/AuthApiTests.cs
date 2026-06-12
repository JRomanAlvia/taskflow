using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using NSubstitute;
using TaskFlow.Domain;
using TaskFlow.Infrastructure;

namespace TaskFlow.Web.Tests;

public sealed class AuthApiTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 6, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly TaskFlowApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Register_with_valid_credentials_returns_201_with_the_new_user_id()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { username = "alice", password = "Password1!" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("id").GetGuid().Should().NotBeEmpty();
        await _factory.UserRepository.Received(1).AddAsync(
            Arg.Is<User>(u => u.Username == "alice"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_with_a_taken_username_returns_409()
    {
        var existing = User.Rehydrate(Guid.NewGuid(), "alice", "some-hash", Now);
        _factory.UserRepository.GetByUsernameAsync("alice", Arg.Any<CancellationToken>()).Returns(existing);
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { username = "alice", password = "Password1!" });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync()).Should().Contain("already taken");
    }

    [Fact]
    public async Task Register_with_a_short_password_returns_400_with_a_camelCase_field_key()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { username = "alice", password = "short" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        errors.TryGetProperty("password", out _).Should().BeTrue("field keys must be camelCase");
        errors.TryGetProperty("Password", out _).Should().BeFalse();
    }

    [Fact]
    public async Task Register_with_missing_fields_reports_all_invalid_fields_in_one_400()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new { });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        errors.TryGetProperty("username", out _).Should().BeTrue();
        errors.TryGetProperty("password", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Login_returns_a_token_that_authenticates_protected_calls()
    {
        var hasher = new BcryptPasswordHasher();
        var user = User.Rehydrate(Guid.NewGuid(), "alice", hasher.Hash("Password1!"), Now);
        _factory.UserRepository.GetByUsernameAsync("alice", Arg.Any<CancellationToken>()).Returns(user);
        _factory.UserRepository.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        using var client = _factory.CreateClient();

        var login = await client.PostAsJsonAsync(
            "/api/auth/login", new { username = "alice", password = "Password1!" });

        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        token.Should().NotBeNullOrWhiteSpace();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var me = await client.SendAsync(request);

        me.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await me.Content.ReadFromJsonAsync<JsonElement>();
        profile.GetProperty("id").GetGuid().Should().Be(user.Id);
        profile.GetProperty("username").GetString().Should().Be("alice");
        profile.GetProperty("createdAt").GetDateTimeOffset().Should().Be(Now);
    }

    [Fact]
    public async Task Login_failures_are_generic_401s_indistinguishable_between_causes()
    {
        var hasher = new BcryptPasswordHasher();
        var user = User.Rehydrate(Guid.NewGuid(), "alice", hasher.Hash("CorrectPassword1"), Now);
        _factory.UserRepository.GetByUsernameAsync("alice", Arg.Any<CancellationToken>()).Returns(user);
        // "bob" is unknown: the substitute returns null by default.
        using var client = _factory.CreateClient();

        var wrongPassword = await client.PostAsJsonAsync(
            "/api/auth/login", new { username = "alice", password = "WrongPassword1" });
        var unknownUser = await client.PostAsJsonAsync(
            "/api/auth/login", new { username = "bob", password = "WrongPassword1" });

        wrongPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        unknownUser.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        // Bodies differ only by the per-request traceId, so compare the meaningful fields.
        var wrongPasswordBody = await wrongPassword.Content.ReadFromJsonAsync<JsonElement>();
        var unknownUserBody = await unknownUser.Content.ReadFromJsonAsync<JsonElement>();
        wrongPasswordBody.GetProperty("detail").GetString().Should().Be("Invalid username or password.");
        unknownUserBody.GetProperty("detail").GetString().Should().Be(
            wrongPasswordBody.GetProperty("detail").GetString(),
            "the two failure causes must be indistinguishable");
        unknownUserBody.GetProperty("title").GetString().Should().Be(
            wrongPasswordBody.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Login_with_missing_fields_returns_400_not_401()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        errors.TryGetProperty("username", out _).Should().BeTrue();
        errors.TryGetProperty("password", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Me_without_a_token_returns_401_with_an_empty_body()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
    }
}

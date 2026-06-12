using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using TaskFlow.Application;
using TaskFlow.Domain;
using TaskFlow.Infrastructure;

namespace TaskFlow.Web.Tests;

/// <summary>
/// Boots the real Web host with the repositories replaced by NSubstitute fakes and a
/// fixed JWT configuration, so API tests exercise routing, model binding, bearer
/// authentication, and exception mapping without a database or Docker.
/// </summary>
public sealed class TaskFlowApiFactory : WebApplicationFactory<Program>
{
    private static readonly JwtOptions TestJwtOptions = new()
    {
        Issuer = "TaskFlow.Tests",
        Audience = "TaskFlow.Tests",
        // Obviously-fake test key; only needs to clear the 32-byte HS256 minimum.
        SigningKey = "taskflow-api-tests-signing-key-0123456789",
        ExpiryMinutes = 60
    };

    private static readonly JwtTokenService TokenService = new(TestJwtOptions, TimeProvider.System);

    public ITaskRepository TaskRepository { get; } = Substitute.For<ITaskRepository>();
    public IUserRepository UserRepository { get; } = Substitute.For<IUserRepository>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Appended after the app's JSON sources, so these values win at resolution time;
        // the host binds JwtOptions lazily from the built configuration for exactly this
        // reason (see ServiceCollectionExtensions.AddJwtAuthentication).
        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = TestJwtOptions.Issuer,
            ["Jwt:Audience"] = TestJwtOptions.Audience,
            ["Jwt:SigningKey"] = TestJwtOptions.SigningKey,
            ["Jwt:ExpiryMinutes"] = TestJwtOptions.ExpiryMinutes.ToString()
        }));

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ITaskRepository>();
            services.RemoveAll<IUserRepository>();
            services.AddSingleton(TaskRepository);
            services.AddSingleton(UserRepository);
        });
    }

    /// <summary>Mints a real bearer token signed with the same options the host validates.</summary>
    public static string CreateTokenFor(User user) => TokenService.CreateToken(user);

    /// <summary>A client pre-authenticated as the given user.</summary>
    public HttpClient CreateClientFor(User user)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateTokenFor(user));
        return client;
    }
}

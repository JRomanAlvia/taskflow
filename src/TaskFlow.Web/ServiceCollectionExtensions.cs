using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using TaskFlow.Application;
using TaskFlow.Infrastructure;

namespace TaskFlow.Web;

/// <summary>Composition-root helpers that keep Program.cs declarative.</summary>
internal static class ServiceCollectionExtensions
{
    /// <summary>
    /// Wires the Clean Architecture graph: the Npgsql data source, the Infrastructure
    /// adapters behind their Application ports, and the use-case services.
    /// </summary>
    public static IServiceCollection AddTaskFlowServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("TaskFlow")
            ?? throw new InvalidOperationException("Connection string 'TaskFlow' is not configured.");

        services.AddSingleton(NpgsqlDataSource.Create(connectionString));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<TaskService>();
        services.AddScoped<AuthService>();

        return services;
    }

    /// <summary>
    /// JWT bearer authentication that validates issuer, audience, lifetime, and
    /// signature against the same Jwt configuration section the token issuer signs with.
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        // Bound lazily so the options resolve from the fully-built configuration (test
        // hosts append overriding sources after Program runs); the JwtTokenService
        // constructor fail-fasts on a missing or weak key when resolved at startup.
        services.AddSingleton(_ => configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions());

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        // Configured through DI rather than an inline capture so the validation
        // parameters always agree with the JwtOptions singleton the issuer uses.
        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<JwtOptions>((options, jwt) =>
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey))
                });

        services.AddAuthorization();

        return services;
    }
}

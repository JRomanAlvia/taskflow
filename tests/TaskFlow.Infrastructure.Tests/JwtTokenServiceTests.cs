using System.Text;
using FluentAssertions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using NSubstitute;
using TaskFlow.Domain;

namespace TaskFlow.Infrastructure.Tests;

/// <summary>
/// Pure unit tests for the JWT token service — no Postgres fixture or Docker required.
/// </summary>
public class JwtTokenServiceTests
{
    // Obviously fake test-only key; the real key comes from configuration (never source).
    private const string SigningKey = "unit-test-signing-key-0123456789abcdef";
    private const string Issuer = "taskflow-api";
    private const string Audience = "taskflow-web";
    private const int ExpiryMinutes = 60;

    // Anchored to real now because ValidateTokenAsync checks lifetime against the wall
    // clock; truncated to whole seconds so the exp/iat claims round-trip exactly.
    private static readonly DateTimeOffset Now =
        DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

    [Fact]
    public async Task Created_token_validates_and_carries_the_user_identity_claims()
    {
        var user = User.Rehydrate(Guid.NewGuid(), "user1", "irrelevant-hash", Now);
        var token = CreateService().CreateToken(user);

        var result = await new JsonWebTokenHandler()
            .ValidateTokenAsync(token, ValidationParameters(SigningKey));

        result.IsValid.Should().BeTrue(result.Exception?.Message);
        result.Claims["sub"].Should().Be(user.Id.ToString());
        result.Claims["unique_name"].Should().Be("user1");
        result.Claims["iss"].Should().Be(Issuer);
        result.Claims["aud"].Should().Be(Audience);
    }

    [Fact]
    public void Token_expires_at_issue_time_plus_the_configured_minutes()
    {
        var token = CreateService().CreateToken(SomeUser());

        var jwt = new JsonWebToken(token);

        // The fixed TimeProvider has whole-second precision, so exp/iat are exact.
        jwt.ValidTo.Should().Be(Now.UtcDateTime.AddMinutes(ExpiryMinutes));
        jwt.IssuedAt.Should().Be(Now.UtcDateTime);
    }

    [Fact]
    public async Task Validation_rejects_a_token_signed_with_a_different_key()
    {
        var token = CreateService().CreateToken(SomeUser());

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            token, ValidationParameters("a-completely-different-key-0123456789"));

        result.IsValid.Should().BeFalse();
        result.Exception.Should().BeAssignableTo<SecurityTokenSignatureKeyNotFoundException>();
    }

    [Fact]
    public async Task Validation_rejects_an_expired_token()
    {
        // Issued two hours ago with a one-hour lifetime: expired one hour ago.
        var service = CreateService(now: Now.AddHours(-2));
        var token = service.CreateToken(SomeUser());

        var result = await new JsonWebTokenHandler()
            .ValidateTokenAsync(token, ValidationParameters(SigningKey));

        result.IsValid.Should().BeFalse();
        result.Exception.Should().BeAssignableTo<SecurityTokenExpiredException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_rejects_a_missing_signing_key(string missingKey)
    {
        var act = () => CreateService(Options(signingKey: missingKey));

        act.Should().Throw<InvalidOperationException>().WithMessage("*signing key*");
    }

    [Fact]
    public void Constructor_rejects_a_signing_key_shorter_than_32_bytes()
    {
        var act = () => CreateService(Options(signingKey: new string('k', 31)));

        act.Should().Throw<InvalidOperationException>().WithMessage("*32 bytes*");
    }

    [Fact]
    public void Constructor_rejects_a_non_positive_expiry()
    {
        var act = () => CreateService(Options(expiryMinutes: 0));

        act.Should().Throw<InvalidOperationException>().WithMessage("*ExpiryMinutes*");
    }

    private static JwtTokenService CreateService(JwtOptions? options = null, DateTimeOffset? now = null)
    {
        var timeProvider = Substitute.For<TimeProvider>();
        timeProvider.GetUtcNow().Returns(now ?? Now);
        return new JwtTokenService(options ?? Options(), timeProvider);
    }

    private static JwtOptions Options(string signingKey = SigningKey, int expiryMinutes = ExpiryMinutes) => new()
    {
        Issuer = Issuer,
        Audience = Audience,
        SigningKey = signingKey,
        ExpiryMinutes = expiryMinutes
    };

    private static TokenValidationParameters ValidationParameters(string key) => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        ClockSkew = TimeSpan.Zero
    };

    private static User SomeUser() =>
        User.Rehydrate(Guid.NewGuid(), "user1", "irrelevant-hash", Now);
}

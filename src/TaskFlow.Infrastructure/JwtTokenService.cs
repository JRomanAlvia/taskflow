using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskFlow.Application;
using TaskFlow.Domain;

namespace TaskFlow.Infrastructure;

/// <summary>
/// HS256 JWT implementation of <see cref="ITokenService"/> on the modern
/// <see cref="JsonWebTokenHandler"/>. Misconfiguration fails fast in the constructor
/// so the host refuses to start rather than issue broken tokens.
/// </summary>
public sealed class JwtTokenService : ITokenService
{
    /// <summary>HS256 requires a key of at least 256 bits.</summary>
    private const int MinSigningKeyBytes = 32;

    private static readonly JsonWebTokenHandler TokenHandler = new();

    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly SigningCredentials _signingCredentials;

    public JwtTokenService(JwtOptions options, TimeProvider timeProvider)
    {
        if (string.IsNullOrWhiteSpace(options.SigningKey))
        {
            throw new InvalidOperationException(
                "JWT signing key is not configured. Provide it via configuration (e.g. Jwt:SigningKey).");
        }

        var keyBytes = Encoding.UTF8.GetBytes(options.SigningKey);
        if (keyBytes.Length < MinSigningKeyBytes)
        {
            throw new InvalidOperationException(
                $"JWT signing key must be at least {MinSigningKeyBytes} bytes for HS256; got {keyBytes.Length}.");
        }

        if (options.ExpiryMinutes <= 0)
        {
            throw new InvalidOperationException(
                $"JWT ExpiryMinutes must be positive; got {options.ExpiryMinutes}.");
        }

        _options = options;
        _timeProvider = timeProvider;
        _signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256);
    }

    public string CreateToken(User user)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [JwtRegisteredClaimNames.UniqueName] = user.Username
            },
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(_options.ExpiryMinutes),
            SigningCredentials = _signingCredentials
        };

        return TokenHandler.CreateToken(descriptor);
    }
}

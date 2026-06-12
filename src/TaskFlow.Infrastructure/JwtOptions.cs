namespace TaskFlow.Infrastructure;

/// <summary>
/// JWT issuing options, bound from configuration by the Web host (e.g. a "Jwt" section).
/// The signing key is a secret: it comes from configuration or the environment, never source.
/// </summary>
public sealed class JwtOptions
{
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SigningKey { get; init; } = string.Empty;
    public int ExpiryMinutes { get; init; }
}

namespace TaskFlow.Web.Contracts;

/// <summary>
/// Body shape for POST /api/auth/login. Nullable for the same reason as
/// <see cref="RegisterRequest"/>: presence is validated by the Application layer.
/// </summary>
public sealed record LoginRequest(string? Username, string? Password);

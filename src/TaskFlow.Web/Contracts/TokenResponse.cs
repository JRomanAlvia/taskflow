namespace TaskFlow.Web.Contracts;

/// <summary>200 body for POST /api/auth/login: { token }.</summary>
public sealed record TokenResponse(string Token);

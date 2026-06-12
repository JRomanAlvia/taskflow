namespace TaskFlow.Web.Contracts;

/// <summary>200 body for GET /api/auth/me: { id, username, createdAt }.</summary>
public sealed record UserResponse(Guid Id, string Username, DateTimeOffset CreatedAt);

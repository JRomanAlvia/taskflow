namespace TaskFlow.Web.Contracts;

/// <summary>201 body for POST /api/auth/register: { id }.</summary>
public sealed record RegisterResponse(Guid Id);

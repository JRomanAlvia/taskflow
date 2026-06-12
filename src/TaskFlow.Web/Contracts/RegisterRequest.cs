namespace TaskFlow.Web.Contracts;

/// <summary>
/// Body shape for POST /api/auth/register. Properties are nullable so presence rules
/// are enforced by the Application layer (camelCase field keys in the 400 body), not
/// by MVC's implicit [Required] (which would use PascalCase model-state keys).
/// </summary>
public sealed record RegisterRequest(string? Username, string? Password);

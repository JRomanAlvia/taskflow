using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace TaskFlow.Web.Configuration;

/// <summary>
/// Registers an HTTP "bearer" (JWT) security scheme on the OpenAPI document and applies it
/// document-wide, so the protected endpoints render as secured and the Scalar UI exposes an
/// Authorize / token input. Anonymous endpoints (register, login) have this inherited requirement
/// cleared per-operation by <see cref="AnonymousOperationSecurityTransformer"/>, so the spec
/// matches runtime — the controllers gate protected actions with <c>[Authorize]</c>.
/// </summary>
internal sealed class JwtBearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    private const string SchemeId = "Bearer";

    public Task TransformAsync(
        OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        var scheme = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Paste the raw JWT from POST /api/auth/login (no \"Bearer \" prefix).",
        };

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeId] = scheme;

        // Document-level requirement: a global "lock" so the Authorize affordance is offered.
        // Public endpoints remain anonymous at runtime (controllers gate with [Authorize]); a
        // global requirement is the simplest, demo-friendly shape (KISS) and matches how the
        // token is actually used (one bearer for every protected call).
        var reference = new OpenApiSecuritySchemeReference(SchemeId, document);
        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement { [reference] = [] });

        return Task.CompletedTask;
    }
}

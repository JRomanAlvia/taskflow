using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace TaskFlow.Web.Configuration;

/// <summary>
/// Clears the inherited document-level Bearer requirement on anonymous operations by setting an
/// empty operation-level <c>security: []</c>, so public endpoints (register, login) read as public
/// and Scalar drops the lock. Protected operations are left untouched and keep the global Bearer
/// requirement. An operation transformer is used (not the document transformer) because the
/// per-operation endpoint metadata — which carries <see cref="AllowAnonymousAttribute"/> /
/// <see cref="AuthorizeAttribute"/> — is exposed through the operation transformer context's
/// <c>ApiDescription</c>, whereas the Microsoft.OpenApi v2 document model the document transformer
/// sees has no clean back-reference to that metadata.
/// </summary>
internal sealed class AnonymousOperationSecurityTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;

        // [AllowAnonymous] wins over [Authorize] in ASP.NET Core's own resolution, so check it first.
        var isAnonymous =
            metadata.OfType<IAllowAnonymous>().Any() ||
            !metadata.OfType<IAuthorizeData>().Any();

        if (isAnonymous)
        {
            // Empty (not null) requirement list overrides the document-level requirement: the spec
            // then states this operation needs no security, which is what runtime actually allows.
            operation.Security = [];
        }

        return Task.CompletedTask;
    }
}

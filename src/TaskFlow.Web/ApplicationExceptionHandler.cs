using Microsoft.AspNetCore.Diagnostics;
using TaskFlow.Application;

namespace TaskFlow.Web;

/// <summary>
/// Maps the Application layer's exceptions to the contract's status codes:
/// ValidationException → 400 with the camelCase field-error dictionary,
/// UnauthorizedException → 401, NotFoundException → 404, ConflictException → 409.
/// Anything else becomes an opaque 500 so internals never leak; the surrounding
/// exception-handler middleware has already logged the exception.
/// </summary>
internal sealed class ApplicationExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var result = exception switch
        {
            ValidationException ex => Results.ValidationProblem(ex.Errors),
            UnauthorizedException ex => Results.Problem(
                detail: ex.Message, statusCode: StatusCodes.Status401Unauthorized),
            NotFoundException ex => Results.Problem(
                detail: ex.Message, statusCode: StatusCodes.Status404NotFound),
            ConflictException ex => Results.Problem(
                detail: ex.Message, statusCode: StatusCodes.Status409Conflict),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };

        await result.ExecuteAsync(httpContext);
        return true;
    }
}

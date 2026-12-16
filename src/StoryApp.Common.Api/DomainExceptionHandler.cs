using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using StoryApp.Common.Domain;

namespace StoryApp.Common.Api;

/// <summary>
/// Answers a broken domain rule with a 422 ProblemDetails (ADR-0011): its message as <c>detail</c> and its code as the
/// extension <c>code</c>, like an <c>Error</c>'s. Any other exception is left to the next handler, and ends as a 500.
/// </summary>
public sealed class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
        {
            return false;
        }

        // Built the same way as an Error's answer (ErrorResults), so both read the same.
        await TypedResults.Problem(
                detail: domainException.Message,
                statusCode: StatusCodes.Status422UnprocessableEntity,
                extensions: new Dictionary<string, object?> { ["code"] = domainException.Code })
            .ExecuteAsync(httpContext);
        return true;
    }
}

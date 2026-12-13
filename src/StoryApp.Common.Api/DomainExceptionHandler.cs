using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using StoryApp.Common.Domain;

namespace StoryApp.Common.Api;

/// <summary>
/// Answers a broken domain rule with a 422 ProblemDetails (ADR-0011): its message as <c>detail</c> and its code as the
/// extension <c>code</c>, like an <c>Error</c>'s. Any other exception is left to the next handler, and ends as a 500.
/// </summary>
public sealed class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Detail = domainException.Message,
                Extensions = { ["code"] = domainException.Code },
            },
        });
    }
}

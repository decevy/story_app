using Microsoft.AspNetCore.Diagnostics;
using StoryApp.Common;

namespace StoryApp.Host;

/// <summary>
/// Turns the exceptions the modules throw on purpose into their ProblemDetails answer (ADR-0011).
/// Anything it leaves alone becomes a 500 without details.
/// </summary>
internal sealed class ProblemDetailsExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ConflictException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = StatusCodes.Status409Conflict, Detail = exception.Message },
        });
    }
}

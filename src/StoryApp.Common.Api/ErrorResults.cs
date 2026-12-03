using ErrorOr;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace StoryApp.Common.Api;

/// <summary>Turns the errors a module returns into its ProblemDetails answer (ADR-0011).</summary>
public static class ErrorResults
{
    /// <summary>
    /// The answer for the first error: its <see cref="ErrorType"/> gives the status, its description the
    /// <c>detail</c> and its code the extension <c>code</c>. A failure or unexpected error is a bug: a 500 without details.
    /// </summary>
    public static ProblemHttpResult ToProblem(this IReadOnlyList<Error> errors)
    {
        var error = errors[0];

        int? status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => null,
        };

        if (status is null)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        return TypedResults.Problem(
            detail: error.Description,
            statusCode: status,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using StoryApp.Common.Api;
using StoryApp.Modules.Stories.Api.Stories;
using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Api;

public static class StoriesEndpoints
{
    public static IEndpointRouteBuilder MapStoriesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Protected by the host's default policy: without a valid token the answer is a 401 before a handler runs.
        var stories = endpoints.MapGroup("/api/stories")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        stories.MapPost("/", StartAsync)
            .ProducesValidationProblem();

        return endpoints;
    }

    private static async Task<Created<StoryResponse>> StartAsync(
        StartStoryRequest request, ClaimsPrincipal user, StoryService stories, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId(user);
        var story = await stories.StartAsync(userId, request.Title, cancellationToken);

        return TypedResults.Created($"/api/stories/{story.Id}", StoryResponse.WithoutPassages(story, userId));
    }

    // The host's default policy only lets valid tokens through, and a valid token always has a sub.
    private static UserId CurrentUserId(ClaimsPrincipal user) =>
        user.GetUserId() is { } id
            ? UserId.From(id)
            : throw new InvalidOperationException("An authenticated user has no user id.");
}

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

        stories.MapGet("/", ListAsync);

        stories.MapGet("/{id}", GetAsync)
            .ProducesProblem(StatusCodes.Status404NotFound);

        stories.MapPost("/", StartAsync)
            .ProducesValidationProblem();

        stories.MapPost("/{id}/passages", WritePassageAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return endpoints;
    }

    // A read goes straight to the module's query interface: a service would only pass it on.
    private static async Task<Ok<StorySummaryResponse[]>> ListAsync(
        ClaimsPrincipal user, IStoriesQueries queries, CancellationToken cancellationToken)
    {
        var stories = await queries.ListForUserAsync(CurrentUserId(user), cancellationToken);

        return TypedResults.Ok(stories.Select(StorySummaryResponse.From).ToArray());
    }

    private static async Task<Results<Ok<StoryResponse>, ProblemHttpResult>> GetAsync(
        StoryId id, ClaimsPrincipal user, IStoriesQueries queries, CancellationToken cancellationToken)
    {
        var story = await queries.GetForUserAsync(CurrentUserId(user), id, cancellationToken);
        if (story.IsError)
        {
            return story.Errors.ToProblem();
        }

        return TypedResults.Ok(StoryResponse.From(story.Value));
    }

    private static async Task<Created<StoryResponse>> StartAsync(
        StartStoryRequest request, ClaimsPrincipal user, StoryService stories, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId(user);
        var story = await stories.StartAsync(userId, request.Title, cancellationToken);

        return TypedResults.Created($"/api/stories/{story.Id}", StoryResponse.WithoutPassages(story, userId));
    }

    // No Location header yet: there is no endpoint to fetch a single passage.
    private static async Task<Results<Created<PassageResponse>, ProblemHttpResult>> WritePassageAsync(
        StoryId id, WritePassageRequest request, ClaimsPrincipal user, StoryService stories, CancellationToken cancellationToken)
    {
        Segment[] segments = [.. request.Segments.Select(segment => segment.ToSegment())];
        var result = await stories.WritePassageAsync(CurrentUserId(user), id, request.SeamBefore, segments, cancellationToken);
        if (result.IsError)
        {
            return result.Errors.ToProblem();
        }

        return TypedResults.Created((string?)null, PassageResponse.From(result.Value));
    }

    // The host's default policy only lets valid tokens through, and a valid token always has a sub.
    private static UserId CurrentUserId(ClaimsPrincipal user) =>
        user.GetUserId() is { } id
            ? UserId.From(id)
            : throw new InvalidOperationException("An authenticated user has no user id.");
}

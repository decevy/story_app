namespace StoryApp.Modules.AiWriting.IntegrationTests;

/// <summary>The Stories endpoints, as a writer's client calls them.</summary>
internal static class StoriesClient
{
    private static readonly TimeSpan s_pollInterval = TimeSpan.FromMilliseconds(50);

    /// <summary>Starts a story with a title of its own, so the model's requests for it can be told apart from others.</summary>
    public static async Task<StoryBody> StartStoryAsync(this HttpClient client, CancellationToken cancellationToken)
    {
        var response = await client.PostAsJsonAsync(
            "/api/stories", new { title = $"The Lighthouse Keeper {Guid.NewGuid():N}" }, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StoryBody>(cancellationToken))!;
    }

    /// <summary>Writes the next passage; <paramref name="body"/> is the request, with its seam before and segments.</summary>
    public static async Task WritePassageAsync(this HttpClient client, Guid storyId, object body, CancellationToken cancellationToken)
    {
        var response = await client.PostAsJsonAsync($"/api/stories/{storyId}/passages", body, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public static async Task<StoryBody> GetStoryAsync(this HttpClient client, Guid storyId, CancellationToken cancellationToken) =>
        (await client.GetFromJsonAsync<StoryBody>($"/api/stories/{storyId}", cancellationToken))!;

    /// <summary>The story once it has <paramref name="count"/> passages: the AI writer works in the background.</summary>
    /// <exception cref="TimeoutException">The story did not get there within <paramref name="timeout"/>.</exception>
    public static async Task<StoryBody> WaitForPassagesAsync(
        this HttpClient client, Guid storyId, int count, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (true)
        {
            var story = await client.GetStoryAsync(storyId, cancellationToken);
            if (story.Passages.Length >= count)
            {
                return story;
            }

            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException($"The story had {story.Passages.Length} passages after {timeout.TotalSeconds}s, not {count}.");
            }

            await Task.Delay(s_pollInterval, cancellationToken);
        }
    }
}

internal sealed record StoryBody(Guid Id, string Title, bool IsYourTurn, WriterBody[] Writers, PassageBody[] Passages);

internal sealed record WriterBody(Guid Id, string Kind, bool IsYou);

internal sealed record PassageBody(int Number, Guid WriterId, string SeamBefore, SegmentBody[] Segments);

internal sealed record SegmentBody(string Text, string SeamAfter);

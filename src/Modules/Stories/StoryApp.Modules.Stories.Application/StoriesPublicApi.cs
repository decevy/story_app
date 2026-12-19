using StoryApp.Modules.Stories.Application.Contracts;
using StoryApp.Modules.Stories.Domain;
using StoryApp.Modules.Stories.PublicApi;

namespace StoryApp.Modules.Stories.Application;

/// <summary>The Stories module's answers to other modules, in the PublicApi's own types.</summary>
internal sealed class StoriesPublicApi(IStoriesQueries queries, StoryService stories) : IStoriesPublicApi
{
    public async Task<StoryContext?> GetContextAsync(Guid storyId, CancellationToken cancellationToken)
    {
        var text = await queries.GetTextAsync(StoryId.From(storyId), cancellationToken);
        if (text is null)
        {
            return null;
        }

        List<StorySegment> segments = [];
        foreach (var passage in text.Passages)
        {
            // Between two passages the text continues with the seam the later one was written with.
            if (segments.Count > 0)
            {
                segments[^1] = segments[^1] with { SeamAfter = ContractMapper.ToPublic(passage.SeamBefore) };
            }

            segments.AddRange(passage.Segments.Select(segment => new StorySegment(segment.Text, ContractMapper.ToPublic(segment.SeamAfter))));
        }

        return new StoryContext(text.Title, text.Passages.Count, segments);
    }

    public async Task WriteAsAiWriterAsync(Guid storyId, int passageNumber, AiPassage passage, CancellationToken cancellationToken)
    {
        Segment[] segments = [.. passage.Segments.Select(segment => new Segment(segment.Text, ContractMapper.ToDomain(segment.SeamAfter)))];
        await stories.WriteAsAiWriterAsync(
            StoryId.From(storyId),
            passageNumber,
            passage.SeamBefore is { } seamBefore ? ContractMapper.ToDomain(seamBefore) : null,
            segments,
            cancellationToken);
    }
}

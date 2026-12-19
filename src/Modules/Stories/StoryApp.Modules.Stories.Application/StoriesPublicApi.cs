using StoryApp.Modules.Stories.Domain;
using StoryApp.Modules.Stories.PublicApi;
using DomainSeam = StoryApp.Modules.Stories.Domain.Seam;
using PublicSeam = StoryApp.Modules.Stories.PublicApi.Seam;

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
                segments[^1] = segments[^1] with { SeamAfter = ToPublic(passage.SeamBefore) };
            }

            segments.AddRange(passage.Segments.Select(segment => new StorySegment(segment.Text, ToPublic(segment.SeamAfter))));
        }

        return new StoryContext(text.Title, text.Passages.Count, segments);
    }

    public async Task WriteAsAiWriterAsync(Guid storyId, int passageNumber, AiPassage passage, CancellationToken cancellationToken)
    {
        Segment[] segments = [.. passage.Segments.Select(segment => new Segment(segment.Text, ToDomain(segment.SeamAfter)))];
        await stories.WriteAsAiWriterAsync(
            StoryId.From(storyId),
            passageNumber,
            passage.SeamBefore is { } seamBefore ? ToDomain(seamBefore) : null,
            segments,
            cancellationToken);
    }

    private static PublicSeam ToPublic(DomainSeam seam) => seam switch
    {
        DomainSeam.Inline => PublicSeam.Inline,
        DomainSeam.Paragraph => PublicSeam.Paragraph,
        DomainSeam.Section => PublicSeam.Section,
        DomainSeam.Chapter => PublicSeam.Chapter,
        _ => throw new ArgumentOutOfRangeException(nameof(seam), seam, "Unknown seam."),
    };

    private static DomainSeam ToDomain(PublicSeam seam) => seam switch
    {
        PublicSeam.Inline => DomainSeam.Inline,
        PublicSeam.Paragraph => DomainSeam.Paragraph,
        PublicSeam.Section => DomainSeam.Section,
        PublicSeam.Chapter => DomainSeam.Chapter,
        _ => throw new ArgumentOutOfRangeException(nameof(seam), seam, "Unknown seam."),
    };
}

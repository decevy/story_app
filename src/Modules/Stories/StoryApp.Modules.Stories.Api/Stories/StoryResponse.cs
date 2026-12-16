using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Api.Stories;

/// <summary>A story as its reader sees it.</summary>
/// <param name="Id">The story's id.</param>
/// <param name="Title">The story's title; <see langword="null"/> while it has none.</param>
/// <param name="IsYourTurn">Whether the user asking may write the next passage.</param>
/// <param name="Writers">The writers in turn order.</param>
/// <param name="Passages">The passages in order.</param>
public sealed record StoryResponse(
    StoryId Id,
    string? Title,
    bool IsYourTurn,
    IReadOnlyList<WriterResponse> Writers,
    IReadOnlyList<PassageResponse> Passages)
{
    /// <summary>The story as <paramref name="userId"/> sees it, without its passages.</summary>
    public static StoryResponse WithoutPassages(Story story, UserId userId) => new(
        story.Id,
        story.Title,
        story.CurrentWriter.UserId == userId,
        [.. story.Writers.Select(writer => new WriterResponse(writer.Id, writer.Kind, writer.UserId == userId))],
        []);

    /// <summary>The story as its reader sees it, with its passages.</summary>
    public static StoryResponse From(StoryDetail story) => new(
        story.Id,
        story.Title,
        story.IsYourTurn,
        [.. story.Writers.Select(writer => new WriterResponse(writer.Id, writer.Kind, writer.IsYou))],
        [.. story.Passages.Select(PassageResponse.From)]);
}

/// <param name="Id">The writer's id, as passages refer to it.</param>
/// <param name="Kind">Whether the writer is a person or the AI.</param>
/// <param name="IsYou">Whether this writer is the user asking.</param>
public sealed record WriterResponse(WriterId Id, WriterKind Kind, bool IsYou);

/// <param name="Number">The place of the passage in the story: 1, 2, 3…</param>
/// <param name="WriterId">The writer who wrote the passage.</param>
/// <param name="SeamBefore">How the passage joins the one before.</param>
/// <param name="Segments">The passage's text, in order.</param>
public sealed record PassageResponse(int Number, WriterId WriterId, Seam SeamBefore, IReadOnlyList<SegmentResponse> Segments)
{
    /// <summary>The passage as every reader of the story sees it.</summary>
    public static PassageResponse From(Passage passage) => new(
        passage.Number,
        passage.WriterId,
        passage.SeamBefore,
        [.. passage.Segments.Select(SegmentResponse.From)]);

    /// <inheritdoc cref="From(Passage)"/>
    public static PassageResponse From(PassageDetail passage) => new(
        passage.Number,
        passage.WriterId,
        passage.SeamBefore,
        [.. passage.Segments.Select(SegmentResponse.From)]);
}

/// <param name="Text">A piece of the passage's text.</param>
/// <param name="SeamAfter">How the text continues after it.</param>
public sealed record SegmentResponse(string Text, Seam SeamAfter)
{
    /// <summary>The segment as every reader of the story sees it.</summary>
    public static SegmentResponse From(Segment segment) => new(segment.Text, segment.SeamAfter);
}

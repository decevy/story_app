using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Application;

/// <summary>A story with its writers and passages, as one user reads it.</summary>
/// <param name="Id">The story's id.</param>
/// <param name="Title">The story's title; <see langword="null"/> while it has none.</param>
/// <param name="IsYourTurn">Whether the user may write the next passage.</param>
/// <param name="Writers">The writers in turn order.</param>
/// <param name="Passages">The passages in order.</param>
public sealed record StoryDetail(
    StoryId Id, string? Title, bool IsYourTurn, IReadOnlyList<WriterDetail> Writers, IReadOnlyList<PassageDetail> Passages);

/// <param name="Id">The writer's id, as passages refer to it.</param>
/// <param name="Kind">Whether the writer is a person or the AI.</param>
/// <param name="IsYou">Whether this writer is the user reading.</param>
public sealed record WriterDetail(WriterId Id, WriterKind Kind, bool IsYou);

/// <param name="Number">The place of the passage in the story: 1, 2, 3…</param>
/// <param name="WriterId">The writer who wrote the passage.</param>
/// <param name="SeamBefore">How the passage joins the one before.</param>
/// <param name="Segments">The passage's text, in order.</param>
public sealed record PassageDetail(int Number, WriterId WriterId, Seam SeamBefore, IReadOnlyList<Segment> Segments);

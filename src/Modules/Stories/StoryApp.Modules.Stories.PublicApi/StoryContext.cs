namespace StoryApp.Modules.Stories.PublicApi;

/// <summary>A story as one running text, without who wrote what.</summary>
/// <param name="Title">The story's title; <see langword="null"/> while it has none.</param>
/// <param name="PassageCount">How many passages the text is made of; the next one gets this plus one as its number.</param>
/// <param name="Segments">
/// The text in order, across passages. Each segment's seam is how the text continues after it: between two passages
/// that is the seam the later passage was written with. The last segment's seam is the seam after the last passage,
/// which the next writer takes over unless they choose another. The first segment opens the first chapter.
/// </param>
public sealed record StoryContext(string? Title, int PassageCount, IReadOnlyList<StorySegment> Segments);

/// <param name="Text">A piece of the story's text.</param>
/// <param name="SeamAfter">How the text continues after it.</param>
public sealed record StorySegment(string Text, Seam SeamAfter);

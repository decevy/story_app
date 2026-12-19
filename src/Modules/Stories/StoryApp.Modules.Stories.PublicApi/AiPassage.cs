namespace StoryApp.Modules.Stories.PublicApi;

/// <summary>A passage the AI writer wrote.</summary>
/// <param name="SeamBefore">
/// How it joins the passage before; <see langword="null"/> takes over the seam that passage ended with.
/// </param>
/// <param name="Segments">Its text, in order: at least one segment.</param>
public sealed record AiPassage(Seam? SeamBefore, IReadOnlyList<StorySegment> Segments);

using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Application;

/// <summary>A story's text as the AI writer reads it: its title and passages, without who wrote them.</summary>
/// <param name="Title">The story's title; <see langword="null"/> while it has none.</param>
/// <param name="Passages">The passages in order.</param>
public sealed record StoryText(string? Title, IReadOnlyList<PassageText> Passages);

/// <param name="SeamBefore">How the passage joins the one before.</param>
/// <param name="Segments">The passage's text, in order.</param>
public sealed record PassageText(Seam SeamBefore, IReadOnlyList<Segment> Segments);

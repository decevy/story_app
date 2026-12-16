using System.ComponentModel.DataAnnotations;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Api.Stories;

/// <param name="SeamBefore">How the passage joins the one before; left out, it takes over the seam the previous passage ended with.</param>
/// <param name="Segments">The passage's text, in order: 1 to 20 segments.</param>
public sealed record WritePassageRequest(
    Seam? SeamBefore,
    [property: Required, MinLength(1), MaxLength(20), NoNullItems] IReadOnlyList<SegmentRequest> Segments);

/// <param name="Text">A piece of the passage's text: not blank, at most 5000 characters.</param>
/// <param name="SeamAfter">How the text continues after it.</param>
public sealed record SegmentRequest(
    [property: Required, MaxLength(5000)] string Text,
    // Nullable with [Required]: a plain Seam left out would quietly become Inline, and [JsonRequired] rejects it
    // while the request is read, with a bare 400 instead of a validation error naming the field.
    [property: Required] Seam? SeamAfter)
{
    // Validation has run before the endpoint does, so SeamAfter is there.
    public Segment ToSegment() => new(Text, SeamAfter!.Value);
}

using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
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
    // Must be in the JSON: without it the request is rejected while it is read, instead of getting the first seam.
    [property: JsonRequired] Seam SeamAfter);

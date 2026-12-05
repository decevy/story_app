using System.ComponentModel.DataAnnotations;

namespace StoryApp.Host;

/// <summary>What checking a token needs, from the configuration section <see cref="Section"/>.</summary>
internal sealed class JwtValidationOptions
{
    public const string Section = "Authentication:Jwt";

    [Required]
    public string Issuer { get; init; } = "";

    [Required]
    public string Audience { get; init; } = "";

    /// <summary>The public half of Identity's signing key, in PEM. Not a secret.</summary>
    [Required]
    public string PublicKey { get; init; } = "";
}

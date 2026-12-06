using System.ComponentModel.DataAnnotations;

namespace StoryApp.Modules.Identity.Infrastructure.AccessTokens;

/// <summary>Settings for access tokens, from the configuration section <see cref="Section"/>.</summary>
internal sealed class AccessTokenOptions
{
    public const string Section = "Identity:AccessTokens";

    /// <summary>How long an access token is valid.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "1.00:00:00")]
    public TimeSpan Lifetime { get; init; }

    /// <summary>Who made the token (<c>iss</c>).</summary>
    [Required]
    public string Issuer { get; init; } = "";

    /// <summary>Who the token is for (<c>aud</c>).</summary>
    [Required]
    public string Audience { get; init; } = "";

    /// <summary>The private EC key (P-256) in PEM; a secret everywhere but on a developer's machine.</summary>
    [Required]
    public string SigningKey { get; init; } = "";
}

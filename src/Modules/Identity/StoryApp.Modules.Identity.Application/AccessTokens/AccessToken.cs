using System.Text;

namespace StoryApp.Modules.Identity.Application.AccessTokens;

/// <summary>A signed access token (a JWT) and the moment it stops being valid.</summary>
public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt)
{
    // Leaves Value out of ToString, so a logged token cannot be used by whoever reads the log.
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("ExpiresAt = ").Append(ExpiresAt);
        return true;
    }
}

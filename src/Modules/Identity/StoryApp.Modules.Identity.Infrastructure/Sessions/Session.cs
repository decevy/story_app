namespace StoryApp.Modules.Identity.Infrastructure.Sessions;

/// <summary>
/// A logged-in device. <see cref="RefreshTokenHash"/> is the SHA-256 hash of the secret half of its refresh token.
/// A session that ends is deleted; one past <see cref="ExpiresAt"/> no longer counts.
/// </summary>
internal sealed class Session
{
    public required Guid Id { get; init; }

    public required Guid UserId { get; init; }

    public required byte[] RefreshTokenHash { get; set; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset ExpiresAt { get; set; }
}

using System.Buffers.Text;
using System.Security.Cryptography;
using StoryApp.Modules.Identity.Application.Sessions;

namespace StoryApp.Modules.Identity.Infrastructure.Sessions;

/// <summary>
/// A refresh token taken apart: <c>&lt;session id&gt;.&lt;secret&gt;</c>. The id finds the session, the secret proves
/// the holder has the current token. Only the SHA-256 hash of the secret is ever stored.
/// </summary>
internal sealed class RefreshTokenParts
{
    private const int SecretLength = 32;

    private readonly byte[] _secret;

    private RefreshTokenParts(SessionId sessionId, byte[] secret)
    {
        SessionId = sessionId;
        _secret = secret;
    }

    public SessionId SessionId { get; }

    /// <summary>A new token for the session, with a fresh random secret.</summary>
    public static RefreshTokenParts New(SessionId sessionId) =>
        new(sessionId, RandomNumberGenerator.GetBytes(SecretLength));

    /// <summary>A token from a client taken apart; <c>null</c> for anything that is not a token of this format.</summary>
    public static RefreshTokenParts? Parse(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 2 || !Guid.TryParse(parts[0], out var id) || id == Guid.Empty)
            return null;

        if (!Base64Url.IsValid(parts[1], out var length) || length != SecretLength)
            return null;

        return new RefreshTokenParts(SessionId.From(id), Base64Url.DecodeFromChars(parts[1]));
    }

    /// <summary>The token as the client gets it. Not <c>ToString</c>, so it never ends up in a log by accident.</summary>
    public string Format() => $"{SessionId.Value}.{Base64Url.EncodeToString(_secret)}";

    /// <summary>What the store keeps instead of the secret.</summary>
    public byte[] SecretHash() => SHA256.HashData(_secret);

    /// <summary>
    /// Whether the secret belongs to the stored hash. Takes the same time whatever the input, so timing tells an
    /// attacker nothing about the hash.
    /// </summary>
    public bool Matches(byte[] secretHash) => CryptographicOperations.FixedTimeEquals(SecretHash(), secretHash);
}

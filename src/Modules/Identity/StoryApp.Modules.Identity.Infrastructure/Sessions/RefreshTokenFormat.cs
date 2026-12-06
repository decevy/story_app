using System.Buffers.Text;
using System.Security.Cryptography;
using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Infrastructure.Sessions;

/// <summary>
/// What a refresh token looks like: <c>&lt;session id&gt;.&lt;secret&gt;</c>. The id finds the session, the secret
/// proves the holder has the current token. Only the SHA-256 hash of the secret is ever stored.
/// </summary>
internal static class RefreshTokenFormat
{
    private const int SecretLength = 32;

    /// <summary>A new token for the session, and the hash of its secret to store.</summary>
    public static (string Token, byte[] SecretHash) Create(SessionId id)
    {
        var secret = RandomNumberGenerator.GetBytes(SecretLength);
        return ($"{id.Value}.{Base64Url.EncodeToString(secret)}", Hash(secret));
    }

    /// <summary>
    /// Splits a token from a client into its session id and secret; <c>null</c> for anything that is not a token
    /// of this format.
    /// </summary>
    public static (SessionId Id, byte[] Secret)? Parse(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 2 || !Guid.TryParse(parts[0], out var id) || id == Guid.Empty)
            return null;

        if (!Base64Url.IsValid(parts[1], out var length) || length != SecretLength)
            return null;

        return (SessionId.From(id), Base64Url.DecodeFromChars(parts[1]));
    }

    public static byte[] Hash(byte[] secret) => SHA256.HashData(secret);

    /// <summary>
    /// Whether the secret belongs to the stored hash. Takes the same time whatever the input, so timing tells an
    /// attacker nothing about the hash.
    /// </summary>
    public static bool Matches(byte[] secret, byte[] secretHash) =>
        CryptographicOperations.FixedTimeEquals(Hash(secret), secretHash);
}

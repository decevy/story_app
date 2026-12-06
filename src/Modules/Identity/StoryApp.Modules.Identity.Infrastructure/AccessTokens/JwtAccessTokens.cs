using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using StoryApp.Modules.Identity.Application.AccessTokens;
using StoryApp.Modules.Identity.Application.Accounts;

namespace StoryApp.Modules.Identity.Infrastructure.AccessTokens;

/// <summary>
/// Access tokens as JWTs signed with ES256 (ADR-0012). The token holds only who it is for and when it is valid;
/// nothing personal, because anyone holding it can read it.
/// </summary>
internal sealed class JwtAccessTokens : IAccessTokens, IDisposable
{
    private readonly JsonWebTokenHandler _handler = new();
    private readonly AccessTokenOptions _options;
    private readonly TimeProvider _time;
    private readonly ECDsa _key;
    private readonly SigningCredentials _credentials;

    public JwtAccessTokens(IOptions<AccessTokenOptions> options, TimeProvider time)
    {
        _options = options.Value;
        _time = time;
        _key = ECDsa.Create();
        _key.ImportFromPem(_options.SigningKey);
        _credentials = new SigningCredentials(new ECDsaSecurityKey(_key), SecurityAlgorithms.EcdsaSha256);
    }

    public AccessToken Issue(UserId userId)
    {
        var now = _time.GetUtcNow();
        var expiresAt = now + _options.Lifetime;

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = userId.Value.ToString() },
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _credentials,
        });

        return new AccessToken(token, expiresAt);
    }

    public void Dispose() => _key.Dispose();
}

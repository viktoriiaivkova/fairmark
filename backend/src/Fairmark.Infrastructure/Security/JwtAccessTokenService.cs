using System.Security.Claims;
using Fairmark.Application.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Fairmark.Infrastructure.Security;

/// <summary>
/// Creates JWT access tokens. The token carries only the user id: the role and the status are read
/// from the database, so their changes apply at once (Architecture Overview).
/// </summary>
public sealed class JwtAccessTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider)
    : IAccessTokenService
{
    private readonly JsonWebTokenHandler _handler = new();

    private readonly SigningCredentials _credentials = new(
        new SymmetricSecurityKey(options.Value.GetKeyBytes()), SecurityAlgorithms.HmacSha256);

    public AccessToken Create(Guid userId)
    {
        var now = timeProvider.GetUtcNow();
        var expiresAt = now + JwtOptions.Lifetime;

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId.ToString())]),
            Issuer = JwtOptions.Issuer,
            Audience = JwtOptions.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _credentials,
        });

        return new AccessToken(token, expiresAt);
    }
}

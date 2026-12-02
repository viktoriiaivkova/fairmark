using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Fairmark.Api.Authentication;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id of the user who sent the request, from the checked token. Use only under [Authorize].</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("The token has no user id."));
}

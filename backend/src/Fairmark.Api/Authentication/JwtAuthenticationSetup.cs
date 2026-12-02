using Fairmark.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Fairmark.Api.Authentication;

public static class JwtAuthenticationSetup
{
    /// <summary>Makes the API check the JWT from the <c>Authorization: Bearer</c> header.</summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        // A missing or weak key stops the API at startup, not at the first login.
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .Validate(
                options => options.HasValidKey(),
                $"'Jwt:SigningKey' must be a Base64 key of at least {JwtOptions.MinKeyBytes} bytes. See the README.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Configured separately, because it needs JwtOptions from the service container.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                // Keep the claim names from the token ("sub") instead of long .NET ones.
                bearer.MapInboundClaims = false;

                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = JwtOptions.Issuer,
                    ValidAudience = JwtOptions.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(jwt.Value.GetKeyBytes()),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = JwtRegisteredClaimNames.Sub,

                    // By default a token works 5 minutes longer than it says.
                    // One server creates and checks tokens, so no extra time is needed.
                    ClockSkew = TimeSpan.Zero,
                };
            });

        return services;
    }
}

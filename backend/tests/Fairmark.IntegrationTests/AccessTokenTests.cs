using Fairmark.Application.Authentication;
using Fairmark.Infrastructure.Security;
using Fairmark.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Fairmark.IntegrationTests;

/// <summary>The API accepts the tokens it creates and rejects the others.</summary>
public class AccessTokenTests(FairmarkApiFactory factory)
{
    [Fact]
    public async Task CreatedToken_IsAcceptedAndCarriesUserId()
    {
        var userId = Guid.CreateVersion7();
        var token = factory.Services.GetRequiredService<IAccessTokenService>().Create(userId);

        var result = await ValidateAsync(token.Value);

        Assert.True(result.IsValid);
        Assert.Equal(userId.ToString(), result.Claims[JwtRegisteredClaimNames.Sub]);
    }

    [Fact]
    public async Task TokenSignedWithAnotherKey_IsRejected()
    {
        var otherKey = new JwtOptions { SigningKey = Convert.ToBase64String(new byte[JwtOptions.MinKeyBytes]) };
        var service = new JwtAccessTokenService(Options.Create(otherKey), TimeProvider.System);

        var result = await ValidateAsync(service.Create(Guid.CreateVersion7()).Value);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ExpiredToken_IsRejected()
    {
        // The token was created 16 minutes ago and is valid for 15.
        var options = factory.Services.GetRequiredService<IOptions<JwtOptions>>();
        var service = new JwtAccessTokenService(options, new PastTimeProvider());

        var result = await ValidateAsync(service.Create(Guid.CreateVersion7()).Value);

        Assert.IsType<SecurityTokenExpiredException>(result.Exception);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not Base64!")]
    [InlineData("dG9vIHNob3J0")] // valid Base64, but too short
    public async Task Api_WithoutValidSigningKey_DoesNotStart(string signingKey)
    {
        await using var brokenFactory = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("Jwt:SigningKey", signingKey));

        var exception = Assert.ThrowsAny<Exception>(() => brokenFactory.CreateClient());

        Assert.Contains("Jwt:SigningKey", exception.ToString());
    }

    // Uses the same rules as the API itself.
    private Task<TokenValidationResult> ValidateAsync(string token)
    {
        var bearerOptions = factory.Services
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);

        return new JsonWebTokenHandler().ValidateTokenAsync(token, bearerOptions.TokenValidationParameters);
    }

    private sealed class PastTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow.AddMinutes(-16);
    }
}

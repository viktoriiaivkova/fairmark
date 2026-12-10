using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Fairmark.Application.Authentication;
using Fairmark.Domain.Authentication;
using Fairmark.Infrastructure.Persistence;
using Fairmark.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Fairmark.IntegrationTests;

/// <summary>Staying signed in: the refresh cookie and renewing the session (FM-28).</summary>
public class SessionTests(FairmarkApiFactory factory)
{
    private const string Password = "test-password";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Login_SetsProtectedRefreshCookie()
    {
        var email = await RegisterAsync();

        var header = RefreshCookie.FindHeader(await LoginAsync(email));

        Assert.NotNull(header);
        var parts = header.Split(';', StringSplitOptions.TrimEntries).Select(part => part.ToLowerInvariant()).ToList();
        Assert.Contains("httponly", parts);
        Assert.Contains("secure", parts);
        Assert.Contains("samesite=strict", parts);
        Assert.Contains("path=/api/auth", parts);
        // AC-1: the cookie survives closing the browser, so it has an expiry date.
        Assert.Contains(parts, part => part.StartsWith("expires=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Register_SetsRefreshCookie()
    {
        using var client = factory.CreateApiClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { firstName = "Olena", lastName = "Koval", email = NewEmail(), password = Password },
            CancellationToken);

        Assert.NotNull(RefreshCookie.FindHeader(response));
    }

    [Fact]
    public async Task Refresh_ReturnsAccessTokenThatOpensMeAndANewCookie()
    {
        var email = await RegisterAsync();
        var token = RefreshCookie.ReadValue(await LoginAsync(email));

        var response = await RefreshAsync(token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual(token, RefreshCookie.ReadValue(response));

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal(email, body.GetProperty("user").GetProperty("email").GetString());
        using var client = factory.CreateApiClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", body.GetProperty("accessToken").GetProperty("value").GetString());
        var me = await client.GetAsync("/api/users/me", CancellationToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Refresh_ManyTimesInARow_KeepsTheSessionAlive()
    {
        var token = RefreshCookie.ReadValue(await LoginAsync(await RegisterAsync()));

        for (var i = 0; i < 3; i++)
        {
            var response = await RefreshAsync(token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            token = RefreshCookie.ReadValue(response);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unknown-token")]
    public async Task Refresh_WithoutValidCookie_Returns401AndDeletesCookie(string? token)
    {
        var response = await RefreshAsync(token);

        await AssertSessionExpiredAsync(response);
    }

    [Fact]
    public async Task Refresh_WhenTwoTabsUseTheSameTokenAtOnce_BothSucceed()
    {
        // AC-5: both tabs send the cookie they have at that moment.
        var token = RefreshCookie.ReadValue(await LoginAsync(await RegisterAsync()));

        var responses = await Task.WhenAll(RefreshAsync(token), RefreshAsync(token));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
    }

    [Fact]
    public async Task Refresh_WithReplacedTokenAfterGracePeriod_Returns401()
    {
        var token = RefreshCookie.ReadValue(await LoginAsync(await RegisterAsync()));
        await RefreshAsync(token);
        await ChangeStoredTokenAsync(token, "replaced_at", DateTimeOffset.UtcNow.AddMinutes(-1));

        await AssertSessionExpiredAsync(await RefreshAsync(token));
    }

    [Fact]
    public async Task Refresh_After7DaysWithoutUse_Returns401()
    {
        // AC-2. The token is aged in the database instead of waiting a week.
        var token = RefreshCookie.ReadValue(await LoginAsync(await RegisterAsync()));
        await ChangeStoredTokenAsync(token, "expires_at", DateTimeOffset.UtcNow.AddSeconds(-1));

        await AssertSessionExpiredAsync(await RefreshAsync(token));
    }

    [Fact]
    public async Task Refresh_WhenUserIsBlocked_Returns401()
    {
        var email = await RegisterAsync();
        var token = RefreshCookie.ReadValue(await LoginAsync(email));
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await dbContext.Users.SingleAsync(user => user.Email == email, CancellationToken);
            user.Block();
            await dbContext.SaveChangesAsync(CancellationToken);
        }

        await AssertSessionExpiredAsync(await RefreshAsync(token));
    }

    [Fact]
    public async Task LoginOnAnotherDevice_DoesNotEndTheFirstSession()
    {
        // AC-6
        var email = await RegisterAsync();
        var laptop = RefreshCookie.ReadValue(await LoginAsync(email));
        var phone = RefreshCookie.ReadValue(await LoginAsync(email));

        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(laptop)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(phone)).StatusCode);
    }

    [Fact]
    public async Task Database_StoresOnlyTheHashOfTheToken()
    {
        var token = RefreshCookie.ReadValue(await LoginAsync(await RegisterAsync()));

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await dbContext.RefreshTokens.AnyAsync(stored => stored.TokenHash == token, CancellationToken));
        Assert.True(await dbContext.RefreshTokens.AnyAsync(
            stored => stored.TokenHash == RefreshTokenValue.Hash(token), CancellationToken));
    }

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    private async Task<string> RegisterAsync()
    {
        var email = NewEmail();
        using var client = factory.CreateApiClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { firstName = "Olena", lastName = "Koval", email, password = Password },
            CancellationToken);
        response.EnsureSuccessStatusCode();
        return email;
    }

    private async Task<HttpResponseMessage> LoginAsync(string email)
    {
        using var client = factory.CreateApiClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new { email, password = Password }, CancellationToken);
        response.EnsureSuccessStatusCode();
        return response;
    }

    private async Task<HttpResponseMessage> RefreshAsync(string? token)
    {
        using var client = factory.CreateApiClient();
        return await client.SendAsync(RefreshCookie.RefreshRequest(token), CancellationToken);
    }

    /// <summary>Sets a time column of the stored token, to test expiry without waiting.</summary>
    private async Task ChangeStoredTokenAsync(string token, string column, DateTimeOffset value)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await dbContext.RefreshTokens.SingleAsync(
            stored => stored.TokenHash == RefreshTokenValue.Hash(token), CancellationToken);
        dbContext.Entry(stored).Property(column switch
        {
            "replaced_at" => nameof(RefreshToken.ReplacedAt),
            "expires_at" => nameof(RefreshToken.ExpiresAt),
            _ => throw new ArgumentOutOfRangeException(nameof(column)),
        }).CurrentValue = value;
        await dbContext.SaveChangesAsync(CancellationToken);
    }

    private static async Task AssertSessionExpiredAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("session_expired", problem.GetProperty("code").GetString());

        // The cookie that no longer works is removed: an expiry date in the past.
        var header = RefreshCookie.FindHeader(response);
        Assert.NotNull(header);
        Assert.Contains("expires=Thu, 01 Jan 1970", header, StringComparison.OrdinalIgnoreCase);
    }
}

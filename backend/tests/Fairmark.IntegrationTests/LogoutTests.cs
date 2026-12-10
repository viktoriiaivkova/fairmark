using System.Net;
using System.Net.Http.Json;
using Fairmark.IntegrationTests.Infrastructure;

namespace Fairmark.IntegrationTests;

/// <summary>Logging out over HTTP (FM-29).</summary>
public class LogoutTests(FairmarkApiFactory factory)
{
    private const string Password = "test-password";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Logout_Returns204AndDeletesTheCookie()
    {
        var token = await LoginAsync(await RegisterAsync());

        var response = await LogoutAsync(token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var header = RefreshCookie.FindHeader(response);
        Assert.NotNull(header);
        Assert.Contains("expires=Thu, 01 Jan 1970", header, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Refresh_AfterLogout_IsRejected()
    {
        // AC-3: the old refresh token no longer works.
        var token = await LoginAsync(await RegisterAsync());

        await LogoutAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(token)).StatusCode);
    }

    [Fact]
    public async Task Logout_EndsAlsoTheTokenReplacedAMomentAgo()
    {
        var first = await LoginAsync(await RegisterAsync());
        var second = RefreshCookie.ReadValue(await RefreshAsync(first));

        await LogoutAsync(second);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(first)).StatusCode);
    }

    [Fact]
    public async Task Logout_KeepsSessionsOnOtherDevices()
    {
        // AC-5
        var email = await RegisterAsync();
        var laptop = await LoginAsync(email);
        var phone = await LoginAsync(email);

        await LogoutAsync(laptop);

        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(phone)).StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unknown-token")]
    public async Task Logout_WithoutValidCookie_StillReturns204(string? token)
    {
        var response = await LogoutAsync(token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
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

    /// <summary>Logs in and returns the refresh token from the cookie.</summary>
    private async Task<string> LoginAsync(string email)
    {
        using var client = factory.CreateApiClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new { email, password = Password }, CancellationToken);
        response.EnsureSuccessStatusCode();
        return RefreshCookie.ReadValue(response);
    }

    private async Task<HttpResponseMessage> RefreshAsync(string token)
    {
        using var client = factory.CreateApiClient();
        return await client.SendAsync(RefreshCookie.RefreshRequest(token), CancellationToken);
    }

    private async Task<HttpResponseMessage> LogoutAsync(string? token)
    {
        using var client = factory.CreateApiClient();
        return await client.SendAsync(RefreshCookie.Request("/api/auth/logout", token), CancellationToken);
    }
}

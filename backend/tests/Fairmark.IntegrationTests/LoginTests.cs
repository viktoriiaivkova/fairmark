using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Fairmark.Infrastructure.Persistence;
using Fairmark.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Fairmark.IntegrationTests;

/// <summary>Logging in over HTTP (FM-27).</summary>
public class LoginTests(FairmarkApiFactory factory)
{
    private const string LoginUrl = "/api/auth/login";
    private const string Password = "test-password";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Login_WithCorrectCredentials_ReturnsTokenThatOpensMe()
    {
        var email = await RegisterAsync();

        var response = await LoginAsync(email, Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal(email, body.GetProperty("user").GetProperty("email").GetString());

        using var client = factory.CreateApiClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", body.GetProperty("accessToken").GetProperty("value").GetString());
        var me = await client.GetAsync("/api/users/me", CancellationToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Login_TrimsEmailAndIgnoresLetterCase()
    {
        var email = await RegisterAsync();

        var response = await LoginAsync($"  {email.ToUpperInvariant()} ", Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401InvalidCredentials()
    {
        var email = await RegisterAsync();

        var response = await LoginAsync(email, "wrong-password");

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "invalid_credentials");
    }

    [Fact]
    public async Task Login_WithUnknownEmail_Returns401InvalidCredentials()
    {
        var response = await LoginAsync(NewEmail(), Password);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "invalid_credentials");
    }

    [Fact]
    public async Task Login_WhenBlocked_Returns403AccountBlocked()
    {
        var email = await RegisterAsync();
        await BlockAsync(email);

        var response = await LoginAsync(email, Password);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "account_blocked");
    }

    [Fact]
    public async Task Login_WhenBlockedAndPasswordIsWrong_Returns401InvalidCredentials()
    {
        var email = await RegisterAsync();
        await BlockAsync(email);

        var response = await LoginAsync(email, "wrong-password");

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "invalid_credentials");
    }

    [Fact]
    public async Task Login_WithPasswordOfSpacesOnly_Works()
    {
        // Registration accepts such a password (FM-26 AC-4), so login must too.
        var email = await RegisterAsync("        ");

        var response = await LoginAsync(email, "        ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithEmptyFields_Returns400ForEachField()
    {
        var response = await LoginAsync("  ", "");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        var errors = problem.GetProperty("errors");
        Assert.Equal("required", errors.GetProperty("email")[0].GetString());
        Assert.Equal("required", errors.GetProperty("password")[0].GetString());
    }

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    private async Task<string> RegisterAsync(string password = Password)
    {
        var email = NewEmail();
        using var client = factory.CreateApiClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { firstName = "Olena", lastName = "Koval", email, password },
            CancellationToken);
        response.EnsureSuccessStatusCode();
        return email;
    }

    private async Task<HttpResponseMessage> LoginAsync(string email, string password)
    {
        using var client = factory.CreateApiClient();
        return await client.PostAsJsonAsync(LoginUrl, new { email, password }, CancellationToken);
    }

    // There is no "block" endpoint yet (FM-34), so the test changes the account directly.
    private async Task BlockAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await dbContext.Users.SingleAsync(user => user.Email == email, CancellationToken);
        user.Block();
        await dbContext.SaveChangesAsync(CancellationToken);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal(code, problem.GetProperty("code").GetString());
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Fairmark.Domain.Users;
using Fairmark.Infrastructure.Persistence;
using Fairmark.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Fairmark.IntegrationTests;

/// <summary>Registration over HTTP (FM-26).</summary>
public class RegistrationTests(FairmarkApiFactory factory)
{
    private const string RegisterUrl = "/api/auth/register";
    private const string Password = "test-password";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_ReturnsTokenAndNewStudent()
    {
        var email = NewEmail();

        var response = await RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.NotEmpty(body.GetProperty("accessToken").GetProperty("value").GetString()!);
        var user = body.GetProperty("user");
        Assert.Equal("Olena", user.GetProperty("firstName").GetString());
        Assert.Equal("Koval", user.GetProperty("lastName").GetString());
        Assert.Equal(email, user.GetProperty("email").GetString());
        Assert.Equal("student", user.GetProperty("systemRole").GetString());
    }

    [Fact]
    public async Task Register_SavesActiveStudentWithPasswordHash()
    {
        var email = NewEmail();

        await RegisterAsync(email);

        var user = await FindUserAsync(email);
        Assert.Equal(SystemRole.Student, user.SystemRole);
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.NotEmpty(user.PasswordHash);
        Assert.DoesNotContain(Password, user.PasswordHash);
    }

    [Fact]
    public async Task Register_NeverReturnsPasswordOrHash()
    {
        var email = NewEmail();

        var response = await RegisterAsync(email);
        var body = await response.Content.ReadAsStringAsync(CancellationToken);

        var user = await FindUserAsync(email);
        Assert.DoesNotContain(Password, body);
        Assert.DoesNotContain(user.PasswordHash, body);
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_TrimsEmail()
    {
        var email = NewEmail();

        var response = await RegisterAsync($"  {email}  ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(email, (await FindUserAsync(email)).Email);
    }

    [Fact]
    public async Task Register_IgnoresRoleSentByClient()
    {
        var email = NewEmail();
        using var client = factory.CreateApiClient();

        await client.PostAsJsonAsync(
            RegisterUrl,
            new { firstName = "Olena", lastName = "Koval", email, password = Password, systemRole = "admin" },
            CancellationToken);

        Assert.Equal(SystemRole.Student, (await FindUserAsync(email)).SystemRole);
    }

    [Fact]
    public async Task Register_WithSameEmailInOtherCaseAndSpaces_Returns409()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        var response = await RegisterAsync($" {email.ToUpperInvariant()} ");

        await AssertEmailTakenAsync(response);
    }

    [Fact]
    public async Task Register_SameEmailAtTheSameTime_CreatesOneAccount()
    {
        var email = NewEmail();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => RegisterAsync(email)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        foreach (var response in responses.Where(response => response.StatusCode != HttpStatusCode.Created))
        {
            await AssertEmailTakenAsync(response);
        }
    }

    [Theory]
    [InlineData("firstName", "", "required")]
    [InlineData("firstName", "   ", "required")]
    [InlineData("lastName", "", "required")]
    [InlineData("email", "", "required")]
    [InlineData("email", "olena", "email_invalid")]
    [InlineData("email", "olena@example", "email_invalid")]
    [InlineData("email", "ole na@example.com", "email_invalid")]
    [InlineData("password", "", "password_length")]
    [InlineData("password", "1234567", "password_length")]
    public async Task Register_WithInvalidField_Returns400WithCodeForThatField(
        string field, string value, string expectedCode)
    {
        var response = await RegisterWithFieldAsync(field, value);

        await AssertFieldErrorAsync(response, field, expectedCode);
    }

    [Theory]
    [InlineData("firstName", 101, "too_long")]
    [InlineData("lastName", 101, "too_long")]
    [InlineData("password", 129, "password_length")]
    public async Task Register_WithTooLongField_Returns400(string field, int length, string expectedCode)
    {
        var response = await RegisterWithFieldAsync(field, new string('a', length));

        await AssertFieldErrorAsync(response, field, expectedCode);
    }

    [Theory]
    [InlineData("firstName", 100)]
    [InlineData("lastName", 100)]
    [InlineData("password", 8)]
    [InlineData("password", 128)]
    public async Task Register_WithLengthAtTheLimit_Returns201(string field, int length)
    {
        var response = await RegisterWithFieldAsync(field, new string('a', length));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithEmptyBody_ReportsEveryField()
    {
        using var client = factory.CreateApiClient();

        var response = await client.PostAsJsonAsync(RegisterUrl, new { }, CancellationToken);

        await AssertFieldErrorAsync(response, "firstName", "required");
        await AssertFieldErrorAsync(response, "lastName", "required");
        await AssertFieldErrorAsync(response, "email", "required");
        await AssertFieldErrorAsync(response, "password", "password_length");
    }

    [Fact]
    public async Task Me_WithTokenFromRegistration_ReturnsTheUser()
    {
        var email = NewEmail();
        var registration = await (await RegisterAsync(email)).Content
            .ReadFromJsonAsync<JsonElement>(CancellationToken);
        using var client = factory.CreateApiClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", registration.GetProperty("accessToken").GetProperty("value").GetString());

        var response = await client.GetAsync("/api/users/me", CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal(email, user.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401AsProblemDetails()
    {
        using var client = factory.CreateApiClient();

        var response = await client.GetAsync("/api/users/me", CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // All tests share one database, so every test uses its own email.
    private static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    private Task<HttpResponseMessage> RegisterAsync(string email) => RegisterWithFieldAsync("email", email);

    /// <summary>Sends a valid registration in which one field is replaced.</summary>
    private async Task<HttpResponseMessage> RegisterWithFieldAsync(string field, string value)
    {
        var request = new Dictionary<string, string>
        {
            ["firstName"] = "Olena",
            ["lastName"] = "Koval",
            ["email"] = NewEmail(),
            ["password"] = Password,
        };
        request[field] = value;

        using var client = factory.CreateApiClient();
        return await client.PostAsJsonAsync(RegisterUrl, request, CancellationToken);
    }

    private async Task<User> FindUserAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.Users.SingleAsync(user => user.Email == email, CancellationToken);
    }

    private static async Task AssertEmailTakenAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("email_taken", problem.GetProperty("code").GetString());
    }

    private static async Task AssertFieldErrorAsync(HttpResponseMessage response, string field, string code)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        // ReadFromJsonAsync closes the body after the first read; a string can be read again,
        // so one response can be checked for several fields.
        var body = await response.Content.ReadAsStringAsync(CancellationToken);
        var problem = JsonSerializer.Deserialize<JsonElement>(body);
        var codes = problem.GetProperty("errors").GetProperty(field).EnumerateArray()
            .Select(element => element.GetString());
        Assert.Equal([code], codes);
    }
}

using Fairmark.Application.Authentication;
using Fairmark.Application.Common.Exceptions;
using Fairmark.Application.Users;
using Fairmark.Domain.Users;
using Fairmark.UnitTests.Fakes;

namespace Fairmark.UnitTests.Authentication;

/// <summary>Logging in (FM-27).</summary>
public class LoginServiceTests
{
    private const string Password = "test-password";

    private readonly FakeUserRepository _users = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly LoginService _service;
    private readonly User _olena;

    public LoginServiceTests()
    {
        var sessions = new SessionService(
            new FakeRefreshTokenRepository(), _users, new FakeAccessTokenService(), new FixedTimeProvider());
        _service = new LoginService(_users, _hasher, sessions);
        _olena = User.Register("Olena", "Koval", "olena@example.com", _hasher.Hash(Password), FixedTimeProvider.Now);
        _users.Saved.Add(_olena);
    }

    [Theory]
    [InlineData("olena@example.com")]
    [InlineData("  Olena@Example.COM ")] // AC-1: trimmed and case-insensitive
    public async Task LoginAsync_WithCorrectCredentials_ReturnsTheUserAndToken(string email)
    {
        var result = (await LoginAsync(email, Password)).Result;

        Assert.Equal(UserDto.From(_olena), result.User);
        Assert.Equal($"token of {_olena.Id}", result.AccessToken.Value);
    }

    [Theory]
    [InlineData("olena@example.com", "wrong-password")]
    [InlineData("olena@example.com", " test-password")] // the password is not trimmed
    [InlineData("nobody@example.com", Password)]
    public async Task LoginAsync_WithWrongEmailOrPassword_ThrowsTheSameError(string email, string password)
    {
        // AC-2: the caller cannot tell which of the two was wrong.
        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() => LoginAsync(email, password));

        Assert.Equal(AuthErrorCodes.InvalidCredentials, exception.Code);
    }

    [Fact]
    public async Task LoginAsync_WhenBlockedAndPasswordIsCorrect_ThrowsAccountBlocked()
    {
        _olena.Block();

        var exception = await Assert.ThrowsAsync<ForbiddenException>(() => LoginAsync(_olena.Email, Password));

        Assert.Equal(AuthErrorCodes.AccountBlocked, exception.Code);
    }

    [Fact]
    public async Task LoginAsync_WhenBlockedAndPasswordIsWrong_DoesNotRevealTheBlock()
    {
        _olena.Block();

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            LoginAsync(_olena.Email, "wrong-password"));

        Assert.Equal(AuthErrorCodes.InvalidCredentials, exception.Code);
    }

    private Task<AuthSession> LoginAsync(string email, string password) =>
        _service.LoginAsync(
            new LoginCommand { Email = email, Password = password }, TestContext.Current.CancellationToken);
}

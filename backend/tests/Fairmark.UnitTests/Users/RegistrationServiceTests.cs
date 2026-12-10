using Fairmark.Application.Authentication;
using Fairmark.Application.Common.Exceptions;
using Fairmark.Application.Users;
using Fairmark.Domain.Users;
using Fairmark.UnitTests.Fakes;

namespace Fairmark.UnitTests.Users;

public class RegistrationServiceTests
{
    private readonly FakeUserRepository _users = new();
    private readonly RegistrationService _service;

    public RegistrationServiceTests()
    {
        var clock = new FixedTimeProvider();
        var sessions = new SessionService(
            new FakeRefreshTokenRepository(), _users, new FakeAccessTokenService(), clock);
        _service = new RegistrationService(_users, new FakePasswordHasher(), sessions, clock);
    }

    [Fact]
    public async Task RegisterAsync_SavesActiveStudentWithHashedPassword()
    {
        await _service.RegisterAsync(CreateCommand(), TestContext.Current.CancellationToken);

        var user = Assert.Single(_users.Saved);
        Assert.Equal(SystemRole.Student, user.SystemRole);
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.Equal("hash of test-password", user.PasswordHash);
        Assert.Equal(FixedTimeProvider.Now, user.CreatedAt);
    }

    [Fact]
    public async Task RegisterAsync_ReturnsTheNewAccountAndItsTokens()
    {
        var session = await _service.RegisterAsync(CreateCommand(), TestContext.Current.CancellationToken);
        var result = session.Result;

        var user = Assert.Single(_users.Saved);
        Assert.Equal(new UserDto(user.Id, "Olena", "Koval", "olena@example.com", SystemRole.Student), result.User);
        Assert.Equal($"token of {user.Id}", result.AccessToken.Value);
        Assert.NotEmpty(session.RefreshToken.Value);
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailIsTaken_ThrowsConflictAndSavesNothing()
    {
        _users.ExistingEmail = "olena@example.com";

        // Spaces around the email must not get past the check.
        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            _service.RegisterAsync(CreateCommand("  olena@example.com "), TestContext.Current.CancellationToken));

        Assert.Equal("email_taken", exception.Code);
        Assert.Empty(_users.Saved);
    }

    private static RegisterUserCommand CreateCommand(string email = "olena@example.com") => new()
    {
        FirstName = "Olena",
        LastName = "Koval",
        Email = email,
        Password = "test-password",
    };
}

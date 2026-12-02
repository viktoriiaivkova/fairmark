using Fairmark.Application.Authentication;
using Fairmark.Application.Common.Exceptions;
using Fairmark.Application.Users;
using Fairmark.Domain.Users;

namespace Fairmark.UnitTests.Users;

public class RegistrationServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeUserRepository _users = new();
    private readonly RegistrationService _service;

    public RegistrationServiceTests()
    {
        _service = new RegistrationService(
            _users, new FakePasswordHasher(), new FakeAccessTokenService(), new FixedTimeProvider());
    }

    [Fact]
    public async Task RegisterAsync_SavesActiveStudentWithHashedPassword()
    {
        await _service.RegisterAsync(CreateCommand(), TestContext.Current.CancellationToken);

        var user = Assert.Single(_users.Saved);
        Assert.Equal(SystemRole.Student, user.SystemRole);
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.Equal("hash of test-password", user.PasswordHash);
        Assert.Equal(Now, user.CreatedAt);
    }

    [Fact]
    public async Task RegisterAsync_ReturnsTheNewAccountAndItsToken()
    {
        var result = await _service.RegisterAsync(CreateCommand(), TestContext.Current.CancellationToken);

        var user = Assert.Single(_users.Saved);
        Assert.Equal(new UserDto(user.Id, "Olena", "Koval", "olena@example.com", SystemRole.Student), result.User);
        Assert.Equal($"token of {user.Id}", result.AccessToken.Value);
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

    // Fakes: simple stand-ins, so the service is tested without a database and real hashing.
    private sealed class FakeUserRepository : IUserRepository
    {
        public string? ExistingEmail { get; set; }

        public List<User> Saved { get; } = [];

        public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult(email == ExistingEmail);

        public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Saved.SingleOrDefault(user => user.Id == id));

        public Task AddAsync(User user, CancellationToken cancellationToken)
        {
            Saved.Add(user);
            return Task.CompletedTask;
        }
    }

    private sealed class FakePasswordHasher : IUserPasswordHasher
    {
        public string Hash(string password) => $"hash of {password}";
    }

    private sealed class FakeAccessTokenService : IAccessTokenService
    {
        public AccessToken Create(Guid userId) => new($"token of {userId}", Now);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

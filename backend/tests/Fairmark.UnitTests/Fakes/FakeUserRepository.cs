using Fairmark.Application.Users;
using Fairmark.Domain.Users;

namespace Fairmark.UnitTests.Fakes;

/// <summary>Keeps accounts in a list, so services are tested without a database.</summary>
public sealed class FakeUserRepository : IUserRepository
{
    public string? ExistingEmail { get; set; }

    public List<User> Saved { get; } = [];

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
        Task.FromResult(email == ExistingEmail);

    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Saved.SingleOrDefault(user => user.Id == id));

    // Like citext in the database: letter case is ignored.
    public Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        Task.FromResult(Saved.SingleOrDefault(user =>
            string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase)));

    public Task AddAsync(User user, CancellationToken cancellationToken)
    {
        Saved.Add(user);
        return Task.CompletedTask;
    }
}

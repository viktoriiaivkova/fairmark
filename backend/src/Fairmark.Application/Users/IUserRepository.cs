using Fairmark.Domain.Users;

namespace Fairmark.Application.Users;

/// <summary>Reads and saves accounts. Implemented in Infrastructure with EF Core.</summary>
public interface IUserRepository
{
    /// <summary>Whether an account with this email exists. Letter case is ignored.</summary>
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);

    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Saves a new account.</summary>
    /// <exception cref="Common.Exceptions.ConflictException">
    /// Another request has just taken the same email (code <see cref="UserErrorCodes.EmailTaken"/>).
    /// </exception>
    Task AddAsync(User user, CancellationToken cancellationToken);
}

using Fairmark.Application.Users;
using Fairmark.Domain.Users;
using Microsoft.AspNetCore.Identity;

namespace Fairmark.Infrastructure.Security;

/// <summary>Hashes passwords with the hasher from ASP.NET Core Identity (ADR-001).</summary>
public sealed class UserPasswordHasher : IUserPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    // Compared against when the email is unknown, so that case costs as much time as a real check.
    private readonly string _dummyHash;

    public UserPasswordHasher()
    {
        _dummyHash = Hash(Guid.NewGuid().ToString());
    }

    // The Identity hasher does not use the user argument, and at registration there is no user yet.
    public string Hash(string password) => _hasher.HashPassword(null!, password);

    public bool Verify(string? passwordHash, string password)
    {
        var result = _hasher.VerifyHashedPassword(null!, passwordHash ?? _dummyHash, password);

        // SuccessRehashNeeded: the password is right, only the hash uses older settings.
        return passwordHash is not null && result != PasswordVerificationResult.Failed;
    }
}

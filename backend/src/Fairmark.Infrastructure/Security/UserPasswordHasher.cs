using Fairmark.Application.Users;
using Fairmark.Domain.Users;
using Microsoft.AspNetCore.Identity;

namespace Fairmark.Infrastructure.Security;

/// <summary>Hashes passwords with the hasher from ASP.NET Core Identity (ADR-001).</summary>
public sealed class UserPasswordHasher : IUserPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    // The Identity hasher does not use the user argument, and at registration there is no user yet.
    public string Hash(string password) => _hasher.HashPassword(null!, password);
}

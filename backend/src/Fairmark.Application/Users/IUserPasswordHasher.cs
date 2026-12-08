namespace Fairmark.Application.Users;

/// <summary>Turns a password into a hash that is safe to store, and checks passwords. Implemented in Infrastructure.</summary>
public interface IUserPasswordHasher
{
    string Hash(string password);

    /// <summary>
    /// Whether the password matches the hash. With a null hash (no such user) it does the same work
    /// and returns false, so the answer time does not reveal whether an account exists.
    /// </summary>
    bool Verify(string? passwordHash, string password);
}

using Fairmark.Application.Users;

namespace Fairmark.UnitTests.Fakes;

/// <summary>A readable "hash", so tests can check what was stored.</summary>
public sealed class FakePasswordHasher : IUserPasswordHasher
{
    public string Hash(string password) => $"hash of {password}";

    public bool Verify(string? passwordHash, string password) => passwordHash == Hash(password);
}

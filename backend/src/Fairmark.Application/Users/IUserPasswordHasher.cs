namespace Fairmark.Application.Users;

/// <summary>Turns a password into a hash that is safe to store. Implemented in Infrastructure.</summary>
public interface IUserPasswordHasher
{
    string Hash(string password);
}

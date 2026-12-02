using Fairmark.Domain.Users;

namespace Fairmark.Application.Users;

/// <summary>Account data that is safe to return to the client: there is no password hash (FM-26 AC-8).</summary>
public sealed record UserDto(Guid Id, string FirstName, string LastName, string Email, SystemRole SystemRole)
{
    public static UserDto From(User user) =>
        new(user.Id, user.FirstName, user.LastName, user.Email, user.SystemRole);
}

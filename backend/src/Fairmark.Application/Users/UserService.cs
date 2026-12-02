using Fairmark.Application.Common.Exceptions;

namespace Fairmark.Application.Users;

/// <summary>Reads accounts.</summary>
public sealed class UserService(IUserRepository users)
{
    public async Task<UserDto> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(UserErrorCodes.UserNotFound, $"User {id} does not exist.");

        return UserDto.From(user);
    }
}

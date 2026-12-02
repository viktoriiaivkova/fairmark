using Fairmark.Application.Authentication;
using Fairmark.Application.Common.Exceptions;
using Fairmark.Domain.Users;

namespace Fairmark.Application.Users;

/// <summary>Registers new accounts and logs the new user in (FM-26).</summary>
public sealed class RegistrationService(
    IUserRepository users,
    IUserPasswordHasher passwordHasher,
    IAccessTokenService accessTokens,
    TimeProvider timeProvider)
{
    public async Task<AuthResult> RegisterAsync(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        // User.Register trims the email, so the check must look for the trimmed one too.
        var email = command.Email.Trim();

        if (await users.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException(UserErrorCodes.EmailTaken, "An account with this email already exists.");
        }

        var user = User.Register(
            command.FirstName,
            command.LastName,
            email,
            passwordHasher.Hash(command.Password),
            timeProvider.GetUtcNow());

        await users.AddAsync(user, cancellationToken);

        return new AuthResult(accessTokens.Create(user.Id), UserDto.From(user));
    }
}

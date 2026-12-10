using Fairmark.Application.Common.Exceptions;
using Fairmark.Application.Users;
using Fairmark.Domain.Users;

namespace Fairmark.Application.Authentication;

/// <summary>Logs a user in with email and password (FM-27).</summary>
public sealed class LoginService(
    IUserRepository users,
    IUserPasswordHasher passwordHasher,
    SessionService sessions)
{
    public async Task<AuthSession> LoginAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        // AC-1: trimmed; the database compares emails case-insensitively (citext).
        var user = await users.FindByEmailAsync(command.Email.Trim(), cancellationToken);

        // Checked even when there is no such user, so the answer takes the same time
        // and does not tell whether the email is registered.
        var passwordIsCorrect = passwordHasher.Verify(user?.PasswordHash, command.Password);

        if (user is null || !passwordIsCorrect)
        {
            // AC-2: one answer for an unknown email and a wrong password.
            throw new UnauthorizedException(AuthErrorCodes.InvalidCredentials, "Incorrect email or password.");
        }

        // AC-3: only someone who knows the password learns that the account is blocked.
        if (user.Status == UserStatus.Blocked)
        {
            throw new ForbiddenException(AuthErrorCodes.AccountBlocked, $"User {user.Id} is blocked.");
        }

        // A new session; sessions in other browsers stay as they are (FM-28 AC-6).
        return await sessions.StartAsync(user, cancellationToken);
    }
}

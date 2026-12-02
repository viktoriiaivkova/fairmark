namespace Fairmark.Application.Users;

/// <summary>
/// Input of the registration. A class, not a record: a record prints all its values in <c>ToString()</c>,
/// so the password could end up in a log.
/// </summary>
public sealed class RegisterUserCommand
{
    public required string FirstName { get; init; }

    public required string LastName { get; init; }

    public required string Email { get; init; }

    public required string Password { get; init; }
}

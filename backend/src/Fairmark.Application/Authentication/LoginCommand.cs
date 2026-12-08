namespace Fairmark.Application.Authentication;

/// <summary>Input of logging in. A class, not a record, so the password never appears in <c>ToString()</c>.</summary>
public sealed class LoginCommand
{
    public required string Email { get; init; }

    public required string Password { get; init; }
}

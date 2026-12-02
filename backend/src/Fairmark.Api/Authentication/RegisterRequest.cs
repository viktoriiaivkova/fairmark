using System.ComponentModel.DataAnnotations;
using Fairmark.Application.Users;
using Fairmark.Domain.Users;

namespace Fairmark.Api.Authentication;

/// <summary>
/// Body of the registration request. Error messages are codes: the frontend translates them (ADR-002).
/// Names and email are trimmed before validation; the password is kept exactly as typed.
/// </summary>
public sealed class RegisterRequest
{
    // One @, no spaces or control characters, and a dot in the domain.
    // The built-in [EmailAddress] only looks for an @ and accepts "a b@c".
    private const string EmailPattern = @"^[^\s@\p{C}]+@[^\s@.\p{C}]+(\.[^\s@.\p{C}]+)+$";

    [Required(ErrorMessage = ValidationCodes.Required)]
    [StringLength(User.NameMaxLength, ErrorMessage = ValidationCodes.TooLong)]
    public string FirstName { get; init => field = value?.Trim() ?? ""; } = "";

    [Required(ErrorMessage = ValidationCodes.Required)]
    [StringLength(User.NameMaxLength, ErrorMessage = ValidationCodes.TooLong)]
    public string LastName { get; init => field = value?.Trim() ?? ""; } = "";

    [Required(ErrorMessage = ValidationCodes.Required)]
    [StringLength(User.EmailMaxLength, ErrorMessage = ValidationCodes.TooLong)]
    [RegularExpression(EmailPattern, ErrorMessage = ValidationCodes.EmailInvalid)]
    public string Email { get; init => field = value?.Trim() ?? ""; } = "";

    // No [Required]: it rejects a password of spaces only, but FM-26 AC-4 limits just the length.
    [StringLength(128, MinimumLength = 8, ErrorMessage = ValidationCodes.PasswordLength)]
    public string Password { get; init => field = value ?? ""; } = "";

    public RegisterUserCommand ToCommand() => new()
    {
        FirstName = FirstName,
        LastName = LastName,
        Email = Email,
        Password = Password,
    };
}

using System.ComponentModel.DataAnnotations;
using Fairmark.Application.Authentication;

namespace Fairmark.Api.Authentication;

/// <summary>
/// Body of the login request. Only presence is checked: the format and length rules belong to registration,
/// and a wrong email or password gets the same answer as an unknown one (FM-27 AC-2).
/// </summary>
public sealed class LoginRequest
{
    // Trimmed before the check (FM-27 AC-1), so an email of spaces only is "required".
    [Required(ErrorMessage = ValidationCodes.Required)]
    public string Email { get; init => field = value?.Trim() ?? ""; } = "";

    // Kept exactly as typed. Not [Required]: it rejects a password of spaces only,
    // and registration allows one (FM-26 AC-4 limits only the length).
    [MinLength(1, ErrorMessage = ValidationCodes.Required)]
    public string Password { get; init => field = value ?? ""; } = "";

    public LoginCommand ToCommand() => new() { Email = Email, Password = Password };
}

namespace Fairmark.Api.Authentication;

/// <summary>Codes of field errors. The frontend translates them.</summary>
public static class ValidationCodes
{
    public const string Required = "required";
    public const string TooLong = "too_long";
    public const string EmailInvalid = "email_invalid";
    public const string PasswordLength = "password_length";
}

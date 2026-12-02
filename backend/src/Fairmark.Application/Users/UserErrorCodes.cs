namespace Fairmark.Application.Users;

/// <summary>Error codes the frontend translates (ADR-002, section 5).</summary>
public static class UserErrorCodes
{
    public const string EmailTaken = "email_taken";
    public const string UserNotFound = "user_not_found";
}

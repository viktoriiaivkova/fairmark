namespace Fairmark.Application.Authentication;

/// <summary>Error codes of logging in and sessions. The frontend translates them (ADR-002, section 5).</summary>
public static class AuthErrorCodes
{
    /// <summary>The email does not exist or the password is wrong. One code for both (FM-27 AC-2).</summary>
    public const string InvalidCredentials = "invalid_credentials";

    /// <summary>The credentials are correct, but the account is blocked (FM-27 AC-3, BR-09).</summary>
    public const string AccountBlocked = "account_blocked";

    /// <summary>The session cannot be renewed: no refresh token, or it is no longer valid (FM-28 AC-4).</summary>
    public const string SessionExpired = "session_expired";
}

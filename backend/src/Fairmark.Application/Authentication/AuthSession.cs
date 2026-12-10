namespace Fairmark.Application.Authentication;

/// <summary>
/// Result of logging in, registering or refreshing: what goes into the response body,
/// and the refresh token that goes into the cookie.
/// </summary>
public sealed record AuthSession(AuthResult Result, IssuedRefreshToken RefreshToken);

/// <summary>
/// A new refresh token. A class, not a record, so the value never appears in <c>ToString()</c> and logs.
/// </summary>
public sealed class IssuedRefreshToken(string value, DateTimeOffset expiresAt)
{
    public string Value { get; } = value;

    public DateTimeOffset ExpiresAt { get; } = expiresAt;
}

using Fairmark.Application.Authentication;

namespace Fairmark.Api.Authentication;

/// <summary>
/// The cookie that carries the refresh token (Architecture Overview → Authentication and sessions).
/// JavaScript cannot read it (HttpOnly), it travels only over HTTPS (Secure; browsers also allow
/// http://localhost), never with requests started by other sites (SameSite=Strict),
/// and only to <c>/api/auth</c>, where refresh and logout live.
/// </summary>
public static class RefreshTokenCookie
{
    public const string Name = "fairmark_refresh";
    public const string Path = "/api/auth";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Write(HttpResponse response, IssuedRefreshToken token) =>
        response.Cookies.Append(Name, token.Value, Options(token.ExpiresAt));

    public static void Delete(HttpResponse response) => response.Cookies.Delete(Name, Options(expiresAt: null));

    private static CookieOptions Options(DateTimeOffset? expiresAt) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        // The browser keeps the cookie after it is closed (FM-28 AC-1) until the session would expire anyway.
        Expires = expiresAt,
        IsEssential = true,
    };
}

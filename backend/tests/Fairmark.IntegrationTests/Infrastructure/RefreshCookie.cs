using Fairmark.Api.Authentication;

namespace Fairmark.IntegrationTests.Infrastructure;

/// <summary>Reads the refresh cookie from a response and sends it with a request, as a browser does.</summary>
public static class RefreshCookie
{
    /// <summary>The whole Set-Cookie header of the refresh cookie, or null if the response sets none.</summary>
    public static string? FindHeader(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var headers)
            ? headers.SingleOrDefault(header => header.StartsWith($"{RefreshTokenCookie.Name}=", StringComparison.Ordinal))
            : null;

    /// <summary>The token value from the Set-Cookie header.</summary>
    public static string ReadValue(HttpResponseMessage response)
    {
        var header = FindHeader(response) ?? throw new InvalidOperationException("The response sets no refresh cookie.");
        return header[(RefreshTokenCookie.Name.Length + 1)..header.IndexOf(';')];
    }

    public static HttpRequestMessage RefreshRequest(string? token) => Request("/api/auth/refresh", token);

    /// <summary>A POST that carries the refresh cookie, if a token is given.</summary>
    public static HttpRequestMessage Request(string url, string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        if (token is not null)
        {
            request.Headers.Add("Cookie", $"{RefreshTokenCookie.Name}={token}");
        }

        return request;
    }
}

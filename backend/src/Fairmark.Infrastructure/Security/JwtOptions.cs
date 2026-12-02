namespace Fairmark.Infrastructure.Security;

/// <summary>JWT settings from the <c>Jwt</c> section of the configuration.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HMAC-SHA256 needs a key of at least 256 bits.</summary>
    public const int MinKeyBytes = 32;

    // The API both creates and checks the tokens, so these are fixed rather than configured.
    public const string Issuer = "fairmark-api";
    public const string Audience = "fairmark-web";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Secret key in Base64. It never goes into a committed file:
    /// user secrets locally, an environment variable elsewhere.
    /// </summary>
    public string SigningKey { get; set; } = string.Empty;

    public byte[] GetKeyBytes() => Convert.FromBase64String(SigningKey);

    public bool HasValidKey()
    {
        var buffer = new byte[SigningKey.Length];
        return Convert.TryFromBase64String(SigningKey, buffer, out var length) && length >= MinKeyBytes;
    }
}

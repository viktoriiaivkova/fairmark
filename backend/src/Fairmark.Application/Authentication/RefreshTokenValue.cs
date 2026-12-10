using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Fairmark.Application.Authentication;

/// <summary>Creates refresh token values and the hashes stored in their place.</summary>
public static class RefreshTokenValue
{
    /// <summary>A random 256-bit value, safe to put in a cookie (Base64Url has no "+", "/" or "=").</summary>
    public static string Generate() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    /// <summary>
    /// SHA-256 of the value. A fast hash is enough here: unlike a password, the value is random and
    /// long, so it cannot be guessed from the hash. A stolen database therefore holds no usable tokens.
    /// </summary>
    public static string Hash(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}

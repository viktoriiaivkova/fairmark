using Fairmark.Infrastructure.Security;

namespace Fairmark.IntegrationTests;

/// <summary>The real hasher from ASP.NET Core Identity, used by registration and login.</summary>
public class PasswordHasherTests
{
    private readonly UserPasswordHasher _hasher = new();

    [Fact]
    public void Verify_WithTheSamePassword_ReturnsTrue()
    {
        var hash = _hasher.Hash("test-password");

        Assert.True(_hasher.Verify(hash, "test-password"));
    }

    [Theory]
    [InlineData("Test-password")]
    [InlineData("test-password ")]
    [InlineData("")]
    public void Verify_WithAnotherPassword_ReturnsFalse(string password)
    {
        var hash = _hasher.Hash("test-password");

        Assert.False(_hasher.Verify(hash, password));
    }

    [Fact]
    public void Verify_WithoutHash_ReturnsFalse()
    {
        Assert.False(_hasher.Verify(null, "test-password"));
    }
}

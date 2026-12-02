using Fairmark.Domain.Users;

namespace Fairmark.UnitTests.Users;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Register_CreatesActiveStudent()
    {
        var user = User.Register("Olena", "Koval", "olena@example.com", "hash", Now);

        Assert.Equal(SystemRole.Student, user.SystemRole);
        Assert.Equal(UserStatus.Active, user.Status);
    }

    [Fact]
    public void Register_KeepsGivenValues()
    {
        var user = User.Register("Olena", "Koval", "olena@example.com", "hash", Now);

        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("Olena", user.FirstName);
        Assert.Equal("Koval", user.LastName);
        Assert.Equal("olena@example.com", user.Email);
        Assert.Equal("hash", user.PasswordHash);
        Assert.Equal(Now, user.CreatedAt);
    }

    [Fact]
    public void Register_TrimsNamesAndEmail()
    {
        var user = User.Register(" Olena ", " Koval ", "  olena@example.com  ", "hash", Now);

        Assert.Equal("Olena", user.FirstName);
        Assert.Equal("Koval", user.LastName);
        Assert.Equal("olena@example.com", user.Email);
    }
}

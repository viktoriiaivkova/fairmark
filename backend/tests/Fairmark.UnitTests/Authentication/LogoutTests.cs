using Fairmark.Application.Authentication;
using Fairmark.Domain.Users;
using Fairmark.UnitTests.Fakes;

namespace Fairmark.UnitTests.Authentication;

/// <summary>Ending a session on logout (FM-29).</summary>
public class LogoutTests
{
    private readonly FakeRefreshTokenRepository _tokens = new();
    private readonly FixedTimeProvider _clock = new();
    private readonly SessionService _service;
    private readonly User _olena;

    public LogoutTests()
    {
        var users = new FakeUserRepository();
        _service = new SessionService(_tokens, users, new FakeAccessTokenService(), _clock);
        _olena = User.Register("Olena", "Koval", "olena@example.com", "hash", FixedTimeProvider.Now);
        users.Saved.Add(_olena);
    }

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EndAsync_TheTokenCanNoLongerRenewTheSession()
    {
        var session = await _service.StartAsync(_olena, CancellationToken);

        await _service.EndAsync(session.RefreshToken.Value, CancellationToken);

        Assert.Null(await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken));
        Assert.Equal(_clock.UtcNow, Assert.Single(_tokens.Saved).RevokedAt);
    }

    [Fact]
    public async Task EndAsync_RevokesEveryTokenOfTheSession()
    {
        // The replaced token is still in its grace period; it must not bring the session back.
        var first = await _service.StartAsync(_olena, CancellationToken);
        var second = await _service.TryRefreshAsync(first.RefreshToken.Value, CancellationToken);

        await _service.EndAsync(second!.RefreshToken.Value, CancellationToken);

        Assert.All(_tokens.Saved, token => Assert.NotNull(token.RevokedAt));
        Assert.Null(await _service.TryRefreshAsync(first.RefreshToken.Value, CancellationToken));
    }

    [Fact]
    public async Task EndAsync_KeepsSessionsOfOtherBrowsers()
    {
        // AC-5
        var laptop = await _service.StartAsync(_olena, CancellationToken);
        var phone = await _service.StartAsync(_olena, CancellationToken);

        await _service.EndAsync(laptop.RefreshToken.Value, CancellationToken);

        Assert.NotNull(await _service.TryRefreshAsync(phone.RefreshToken.Value, CancellationToken));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown-token")]
    public async Task EndAsync_WithoutKnownToken_ChangesNothing(string? token)
    {
        var session = await _service.StartAsync(_olena, CancellationToken);

        await _service.EndAsync(token, CancellationToken);

        Assert.NotNull(await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken));
    }
}

using Fairmark.Application.Authentication;
using Fairmark.Domain.Authentication;
using Fairmark.Domain.Users;
using Fairmark.UnitTests.Fakes;

namespace Fairmark.UnitTests.Authentication;

/// <summary>Starting and renewing sessions (FM-28).</summary>
public class SessionServiceTests
{
    private readonly FakeRefreshTokenRepository _tokens = new();
    private readonly FakeUserRepository _users = new();
    private readonly FixedTimeProvider _clock = new();
    private readonly SessionService _service;
    private readonly User _olena;

    public SessionServiceTests()
    {
        _service = new SessionService(_tokens, _users, new FakeAccessTokenService(), _clock);
        _olena = User.Register("Olena", "Koval", "olena@example.com", "hash", FixedTimeProvider.Now);
        _users.Saved.Add(_olena);
    }

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartAsync_StoresOnlyTheHashOfTheToken()
    {
        var session = await _service.StartAsync(_olena, CancellationToken);

        var stored = Assert.Single(_tokens.Saved);
        Assert.Equal(_olena.Id, stored.UserId);
        Assert.Equal(RefreshTokenValue.Hash(session.RefreshToken.Value), stored.TokenHash);
        Assert.DoesNotContain(session.RefreshToken.Value, stored.TokenHash);
    }

    [Fact]
    public async Task StartAsync_ExpiresIn7Days()
    {
        var session = await _service.StartAsync(_olena, CancellationToken);

        Assert.Equal(FixedTimeProvider.Now.AddDays(7), session.RefreshToken.ExpiresAt);
    }

    [Fact]
    public async Task StartAsync_EveryLoginGetsItsOwnSession()
    {
        await _service.StartAsync(_olena, CancellationToken);
        await _service.StartAsync(_olena, CancellationToken);

        Assert.Equal(2, _tokens.Saved.Select(token => token.SessionId).Distinct().Count());
    }

    [Fact]
    public async Task TryRefreshAsync_ReturnsNewTokensOfTheSameSession()
    {
        var first = await _service.StartAsync(_olena, CancellationToken);
        _clock.UtcNow += TimeSpan.FromHours(1);

        var second = await _service.TryRefreshAsync(first.RefreshToken.Value, CancellationToken);

        Assert.NotNull(second);
        Assert.Equal(_olena.Id, second.Result.User.Id);
        Assert.NotEqual(first.RefreshToken.Value, second.RefreshToken.Value);
        Assert.Single(_tokens.Saved.Select(token => token.SessionId).Distinct());
        Assert.Equal(_clock.UtcNow, _tokens.Saved[0].ReplacedAt);
    }

    [Fact]
    public async Task TryRefreshAsync_StartsThe7DaysAgain()
    {
        // AC-2: the session lives as long as it is used at least once every 7 days.
        var session = await _service.StartAsync(_olena, CancellationToken);
        for (var week = 0; week < 4; week++)
        {
            _clock.UtcNow += TimeSpan.FromDays(6);
            session = await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken);
            Assert.NotNull(session);
        }

        Assert.Equal(_clock.UtcNow.AddDays(7), session.RefreshToken.ExpiresAt);
    }

    [Fact]
    public async Task TryRefreshAsync_After7DaysWithoutUse_ReturnsNull()
    {
        var session = await _service.StartAsync(_olena, CancellationToken);
        _clock.UtcNow += TimeSpan.FromDays(7);

        Assert.Null(await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken));
    }

    [Fact]
    public async Task TryRefreshAsync_ReplacedTokenWithinGracePeriod_IsAccepted()
    {
        // AC-5: two tabs refresh at the same moment with the same token.
        var session = await _service.StartAsync(_olena, CancellationToken);
        await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken);
        _clock.UtcNow += RefreshToken.ReplacedGracePeriod;

        Assert.NotNull(await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken));
    }

    [Fact]
    public async Task TryRefreshAsync_ReplacedTokenAfterGracePeriod_ReturnsNull()
    {
        var session = await _service.StartAsync(_olena, CancellationToken);
        await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken);
        _clock.UtcNow += RefreshToken.ReplacedGracePeriod + TimeSpan.FromSeconds(1);

        Assert.Null(await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken));
    }

    [Fact]
    public async Task TryRefreshAsync_UsingReplacedTokenAgain_DoesNotExtendTheGracePeriod()
    {
        var session = await _service.StartAsync(_olena, CancellationToken);
        await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken);
        _clock.UtcNow += TimeSpan.FromSeconds(20);
        await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken);
        _clock.UtcNow += TimeSpan.FromSeconds(20);

        Assert.Null(await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown-token")]
    public async Task TryRefreshAsync_WithoutKnownToken_ReturnsNull(string? token)
    {
        Assert.Null(await _service.TryRefreshAsync(token, CancellationToken));
    }

    [Fact]
    public async Task TryRefreshAsync_WhenUserIsBlocked_ReturnsNull()
    {
        var session = await _service.StartAsync(_olena, CancellationToken);
        _olena.Block();

        Assert.Null(await _service.TryRefreshAsync(session.RefreshToken.Value, CancellationToken));
    }
}

using Fairmark.Application.Users;
using Fairmark.Domain.Authentication;
using Fairmark.Domain.Users;

namespace Fairmark.Application.Authentication;

/// <summary>Starts and renews sessions: access token + refresh token (FM-28).</summary>
public sealed class SessionService(
    IRefreshTokenRepository refreshTokens,
    IUserRepository users,
    IAccessTokenService accessTokens,
    TimeProvider timeProvider)
{
    /// <summary>Starts a new session for a user who has just logged in or registered.</summary>
    public Task<AuthSession> StartAsync(User user, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        return IssueAsync(user, Guid.CreateVersion7(now), now, cancellationToken);
    }

    /// <summary>
    /// Exchanges a refresh token for a new access token and a new refresh token of the same session.
    /// Returns null if the session cannot be renewed: no token, unknown, expired, replaced too long ago,
    /// revoked, or the account is blocked.
    /// </summary>
    public async Task<AuthSession?> TryRefreshAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        var token = await refreshTokens.FindByHashAsync(RefreshTokenValue.Hash(refreshToken), cancellationToken);
        if (token is null || !token.CanBeUsedAt(now))
        {
            return null;
        }

        // The status is read from the database every time, so a blocked user cannot stay signed in.
        var user = await users.FindByIdAsync(token.UserId, cancellationToken);
        if (user is null || user.Status == UserStatus.Blocked)
        {
            return null;
        }

        // Rotation: the old token is replaced; the new one is saved in the same transaction.
        token.MarkReplaced(now);
        return await IssueAsync(user, token.SessionId, now, cancellationToken);
    }

    /// <summary>
    /// Ends the session the refresh token belongs to (FM-29): every token of that browser is revoked,
    /// also one still in its grace period, so none of them can renew the session again (AC-3).
    /// Sessions in other browsers stay active (AC-5). An unknown or missing token changes nothing.
    /// </summary>
    public async Task EndAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return;
        }

        var token = await refreshTokens.FindByHashAsync(RefreshTokenValue.Hash(refreshToken), cancellationToken);
        if (token is null)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        foreach (var sessionToken in await refreshTokens.FindActiveInSessionAsync(token.SessionId, cancellationToken))
        {
            sessionToken.Revoke(now);
        }

        await refreshTokens.SaveChangesAsync(cancellationToken);
    }

    private async Task<AuthSession> IssueAsync(
        User user, Guid sessionId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var value = RefreshTokenValue.Generate();
        var token = RefreshToken.Issue(user.Id, sessionId, RefreshTokenValue.Hash(value), now);

        refreshTokens.Add(token);
        await refreshTokens.SaveChangesAsync(cancellationToken);

        return new AuthSession(
            new AuthResult(accessTokens.Create(user.Id), UserDto.From(user)),
            new IssuedRefreshToken(value, token.ExpiresAt));
    }
}

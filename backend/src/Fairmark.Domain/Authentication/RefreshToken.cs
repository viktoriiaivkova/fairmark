namespace Fairmark.Domain.Authentication;

/// <summary>
/// One refresh token of a session (Architecture Overview → Authentication and sessions).
/// A session is one browser: every refresh replaces its token with a new one, and all tokens
/// of the chain share <see cref="SessionId"/>. Only the hash of the token is stored.
/// </summary>
public sealed class RefreshToken
{
    /// <summary>A session ends after 7 days without use (FM-28 AC-2); every refresh starts the 7 days again.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    /// <summary>
    /// How long a replaced token is still accepted. Two tabs that refresh at the same moment both send
    /// the same token; the slower one must not log the user out (FM-28 AC-5).
    /// </summary>
    public static readonly TimeSpan ReplacedGracePeriod = TimeSpan.FromSeconds(30);

    // Used by EF Core to rebuild a token from a database row.
    private RefreshToken(
        Guid id, Guid userId, Guid sessionId, string tokenHash, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        Id = id;
        UserId = userId;
        SessionId = sessionId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid SessionId { get; private set; }

    public string TokenHash { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>When the token was exchanged for a new one; null while it is the newest.</summary>
    public DateTimeOffset? ReplacedAt { get; private set; }

    /// <summary>When the token was cancelled (logout and similar); null if it was not.</summary>
    public DateTimeOffset? RevokedAt { get; private set; }

    public static RefreshToken Issue(Guid userId, Guid sessionId, string tokenHash, DateTimeOffset now) =>
        new(Guid.CreateVersion7(now), userId, sessionId, tokenHash, now, now + Lifetime);

    /// <summary>Whether the token may be exchanged for a new one at this moment.</summary>
    public bool CanBeUsedAt(DateTimeOffset now) =>
        RevokedAt is null
        && now < ExpiresAt
        && (ReplacedAt is null || now - ReplacedAt <= ReplacedGracePeriod);

    /// <summary>
    /// Marks the token as exchanged. The first moment is kept, so using the token again
    /// within the grace period does not make the grace period longer.
    /// </summary>
    public void MarkReplaced(DateTimeOffset now) => ReplacedAt ??= now;

    /// <summary>Cancels the token for good, for example on logout (FM-29). The first moment is kept.</summary>
    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}

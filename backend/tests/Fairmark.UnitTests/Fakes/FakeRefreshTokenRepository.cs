using Fairmark.Application.Authentication;
using Fairmark.Domain.Authentication;

namespace Fairmark.UnitTests.Fakes;

/// <summary>Keeps refresh tokens in a list. Changes of loaded tokens are "saved" at once, as objects are shared.</summary>
public sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
{
    public List<RefreshToken> Saved { get; } = [];

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(Saved.SingleOrDefault(token => token.TokenHash == tokenHash));

    public Task<IReadOnlyList<RefreshToken>> FindActiveInSessionAsync(
        Guid sessionId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RefreshToken>>(
            Saved.Where(token => token.SessionId == sessionId && token.RevokedAt is null).ToList());

    public void Add(RefreshToken token) => Saved.Add(token);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

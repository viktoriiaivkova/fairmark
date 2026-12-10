using Fairmark.Domain.Authentication;

namespace Fairmark.Application.Authentication;

/// <summary>Reads and saves refresh tokens. Implemented in Infrastructure with EF Core.</summary>
public interface IRefreshTokenRepository
{
    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Adds a new token; it is written by <see cref="SaveChangesAsync"/>.</summary>
    void Add(RefreshToken token);

    /// <summary>Writes new tokens and changes of loaded ones in one transaction.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

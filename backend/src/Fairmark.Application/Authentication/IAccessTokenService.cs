namespace Fairmark.Application.Authentication;

/// <summary>Creates access tokens. Implemented in Infrastructure.</summary>
public interface IAccessTokenService
{
    /// <summary>Creates a token that proves the request comes from this user.</summary>
    AccessToken Create(Guid userId);
}

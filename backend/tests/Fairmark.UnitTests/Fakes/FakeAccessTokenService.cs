using Fairmark.Application.Authentication;

namespace Fairmark.UnitTests.Fakes;

public sealed class FakeAccessTokenService : IAccessTokenService
{
    public AccessToken Create(Guid userId) => new($"token of {userId}", FixedTimeProvider.Now);
}

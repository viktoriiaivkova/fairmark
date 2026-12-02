using Fairmark.Application.Users;

namespace Fairmark.Application.Authentication;

/// <summary>What the client gets when the user is logged in.</summary>
public sealed record AuthResult(AccessToken AccessToken, UserDto User);

namespace Fairmark.Application.Authentication;

/// <summary>An access token and the moment it stops working.</summary>
public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

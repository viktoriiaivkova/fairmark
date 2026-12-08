namespace Fairmark.Application.Common.Exceptions;

/// <summary>The request does not prove who the user is (for example, a wrong password). Mapped to 401.</summary>
public sealed class UnauthorizedException(string code, string message) : AppException(code, message);

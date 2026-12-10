using Fairmark.Api.Authentication;
using Fairmark.Application.Authentication;
using Fairmark.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fairmark.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/auth")]
public sealed class AuthController(
    RegistrationService registrationService,
    LoginService loginService,
    SessionService sessionService) : ControllerBase
{
    /// <summary>Creates an account and logs the new user in (FM-26).</summary>
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<AuthResult>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResult>> Register(
        RegisterRequest request, CancellationToken cancellationToken)
    {
        var session = await registrationService.RegisterAsync(request.ToCommand(), cancellationToken);
        RefreshTokenCookie.Write(Response, session.RefreshToken);

        return Created("/api/users/me", session.Result);
    }

    /// <summary>Logs a user in with email and password (FM-27).</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<AuthResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthResult>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var session = await loginService.LoginAsync(request.ToCommand(), cancellationToken);
        RefreshTokenCookie.Write(Response, session.RefreshToken);

        return session.Result;
    }

    /// <summary>
    /// Renews the session with the refresh token cookie: a new access token in the body,
    /// a new refresh token in the cookie (FM-28).
    /// </summary>
    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType<AuthResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResult>> Refresh(CancellationToken cancellationToken)
    {
        var session = await sessionService.TryRefreshAsync(RefreshTokenCookie.Read(Request), cancellationToken);

        if (session is null)
        {
            // Not an exception: the exception handler clears the response headers,
            // and the cookie that no longer works must be removed.
            RefreshTokenCookie.Delete(Response);
            return ProblemWithCode(StatusCodes.Status401Unauthorized, AuthErrorCodes.SessionExpired);
        }

        RefreshTokenCookie.Write(Response, session.RefreshToken);
        return session.Result;
    }

    /// <summary>
    /// Logs out in this browser (FM-29): the session of the refresh cookie is ended and the cookie removed.
    /// No access token is needed: it may already have run out, and the cookie identifies the session.
    /// Always succeeds, so logging out twice is not an error.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await sessionService.EndAsync(RefreshTokenCookie.Read(Request), cancellationToken);
        RefreshTokenCookie.Delete(Response);

        return NoContent();
    }

    /// <summary>The same ProblemDetails with a <c>code</c> that the exception handler writes (ADR-002, section 5).</summary>
    private ObjectResult ProblemWithCode(int status, string code)
    {
        var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, status);
        problem.Extensions["code"] = code;
        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }
}

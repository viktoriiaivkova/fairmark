using Fairmark.Api.Authentication;
using Fairmark.Application.Authentication;
using Fairmark.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fairmark.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/auth")]
public sealed class AuthController(RegistrationService registrationService, LoginService loginService)
    : ControllerBase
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
        var result = await registrationService.RegisterAsync(request.ToCommand(), cancellationToken);

        return Created("/api/users/me", result);
    }

    /// <summary>Logs a user in with email and password (FM-27).</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<AuthResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthResult>> Login(LoginRequest request, CancellationToken cancellationToken) =>
        await loginService.LoginAsync(request.ToCommand(), cancellationToken);
}

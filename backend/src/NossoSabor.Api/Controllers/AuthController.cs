using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NossoSabor.Api.Web;
using NossoSabor.Application.Auth;

namespace NossoSabor.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(AuthService auth) : ApiControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<AuthResult>> Login(LoginCommand command, CancellationToken cancellationToken) =>
        FromResult(await auth.LoginAsync(command, cancellationToken));

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken) =>
        FromResult(await auth.LogoutAsync(cancellationToken));

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> Me(CancellationToken cancellationToken) =>
        FromResult(await auth.GetCurrentUserAsync(cancellationToken));

    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult<AuthResult>> ChangePassword(ChangePasswordCommand command, CancellationToken cancellationToken) =>
        FromResult(await auth.ChangePasswordAsync(command, cancellationToken));
}

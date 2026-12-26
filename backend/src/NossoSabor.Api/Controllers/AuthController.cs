using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NossoSabor.Api.Web;
using NossoSabor.Application.Accounts;
using NossoSabor.Application.Auth;
using NossoSabor.Domain.Users;

namespace NossoSabor.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(AuthService auth, ProfileService profiles) : ApiControllerBase
{
    /// <summary>Cadastro público. A conta nasce como usuário comum.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Register)]
    public async Task<ActionResult<AuthResult>> Register(RegisterCommand command, CancellationToken cancellationToken) =>
        FromResult(await auth.RegisterAsync(command, cancellationToken));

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

    /// <summary>Com o mesmo limite do login, porque também confere a senha e diz se um e-mail já tem conta.</summary>
    [HttpPost("change-email")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<AuthResult>> ChangeEmail(ChangeEmailCommand command, CancellationToken cancellationToken) =>
        FromResult(await auth.ChangeEmailAsync(command, cancellationToken));

    [HttpPut("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> UpdateProfile(ProfileDetails details, CancellationToken cancellationToken) =>
        FromResult(await profiles.UpdateMineAsync(details, cancellationToken));
}

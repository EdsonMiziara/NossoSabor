using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NossoSabor.Api.Web;
using NossoSabor.Application.Accounts;
using NossoSabor.Application.Auth;
using NossoSabor.Domain.Users;

namespace NossoSabor.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(AuthService auth, EmailLinkService emailLinks, ProfileService profiles) : ApiControllerBase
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

    /// <summary>Com limite, porque confere a senha, diz se um e-mail já tem conta e envia uma mensagem.</summary>
    [HttpPost("change-email")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.SendEmail)]
    public async Task<ActionResult<AuthResult>> ChangeEmail(ChangeEmailCommand command, CancellationToken cancellationToken) =>
        FromResult(await auth.ChangeEmailAsync(command, cancellationToken));

    /// <summary>Envia de novo o link de confirmação para o e-mail de quem está logado.</summary>
    [HttpPost("resend-confirmation")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.SendEmail)]
    public async Task<IActionResult> ResendConfirmation(CancellationToken cancellationToken) =>
        FromResult(await emailLinks.ResendConfirmationAsync(cancellationToken));

    /// <summary>Usa o código do link. Não pede login, porque a pessoa pode abrir o e-mail em outro aparelho.</summary>
    [HttpPost("confirm-email")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<EmailConfirmationResult>> ConfirmEmail(EmailCodeCommand command, CancellationToken cancellationToken) =>
        FromResult(await emailLinks.ConfirmEmailAsync(command, cancellationToken));

    /// <summary>Responde igual quando o e-mail não tem conta.</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.SendEmail)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordCommand command, CancellationToken cancellationToken) =>
        FromResult(await emailLinks.RequestPasswordResetAsync(command, cancellationToken));

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<IActionResult> ResetPassword(ResetPasswordCommand command, CancellationToken cancellationToken) =>
        FromResult(await emailLinks.ResetPasswordAsync(command, cancellationToken));

    [HttpPut("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> UpdateProfile(ProfileDetails details, CancellationToken cancellationToken) =>
        FromResult(await profiles.UpdateMineAsync(details, cancellationToken));
}

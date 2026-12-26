using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Common;
using NossoSabor.Domain.Common;
using NossoSabor.Domain.Users;

namespace NossoSabor.Application.Auth;

public sealed record EmailCodeCommand(string Code);

public sealed record ForgotPasswordCommand(string Email);

public sealed record ResetPasswordCommand(string Code, string NewPassword);

/// <param name="EmailChanged">O link era de uma troca de e-mail: é preciso entrar de novo, com o endereço novo.</param>
public sealed record EmailConfirmationResult(bool EmailChanged);

/// <summary>Confirmação de e-mail e "esqueci minha senha".</summary>
public sealed class EmailLinkService(
    IUserRepository users,
    EmailLinkIssuer issuer,
    IAccountMailer mailer,
    IPasswordHasher passwordHasher,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork)
{
    public async Task<Result> ResendConfirmationAsync(CancellationToken cancellationToken = default)
    {
        var user = currentUser.Id is { } id ? await users.GetByIdAsync(id, cancellationToken) : null;
        if (user is null) return AuthErrors.NotAuthenticated;
        if (user.EmailConfirmed) return Result.Success();
        if (!mailer.IsEnabled) return AuthErrors.EmailUnavailable;

        return await SendAsync(user, EmailLinkPurpose.ConfirmEmail, cancellationToken)
            ? Result.Success()
            : AuthErrors.EmailJustSent;
    }

    /// <summary>A resposta é a mesma quando a conta não existe: não revela quais e-mails têm conta.</summary>
    public async Task<Result> RequestPasswordResetAsync(ForgotPasswordCommand command, CancellationToken cancellationToken = default)
    {
        if (!mailer.IsEnabled) return AuthErrors.EmailUnavailable;

        var user = await users.GetByEmailAsync(Email.Create(command.Email), cancellationToken);
        if (user is { IsBlocked: false })
            await SendAsync(user, EmailLinkPurpose.ResetPassword, cancellationToken);
        return Result.Success();
    }

    /// <summary>Troca a senha, encerra todas as sessões e cancela os outros links da conta.</summary>
    public async Task<Result> ResetPasswordAsync(ResetPasswordCommand command, CancellationToken cancellationToken = default)
    {
        if (AuthErrors.IsWeak(command.NewPassword)) return AuthErrors.WeakPassword;

        var link = await issuer.FindValidAsync(command.Code, cancellationToken);
        if (link?.Purpose != EmailLinkPurpose.ResetPassword) return AuthErrors.InvalidLink;

        var user = await users.GetByIdAsync(link.UserId, cancellationToken);
        if (user is null or { IsBlocked: true } || user.Email != link.Email) return AuthErrors.InvalidLink;

        user.ChangePasswordHash(passwordHasher.Hash(command.NewPassword));
        user.ConfirmEmail(); // quem recebeu o link é dono do endereço
        await issuer.RevokeAsync(user, except: null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<EmailConfirmationResult>> ConfirmEmailAsync(EmailCodeCommand command, CancellationToken cancellationToken = default)
    {
        var link = await issuer.FindValidAsync(command.Code, cancellationToken);
        if (link is null or { Purpose: EmailLinkPurpose.ResetPassword }) return AuthErrors.InvalidLink;

        var user = await users.GetByIdAsync(link.UserId, cancellationToken);
        if (user is null or { IsBlocked: true }) return AuthErrors.InvalidLink;

        var previousEmail = user.Email;
        if (link.Purpose == EmailLinkPurpose.ChangeEmail)
        {
            if (await users.ExistsAsync(link.Email, cancellationToken)) return AuthErrors.EmailInUse;
            user.ChangeEmail(link.Email);
        }
        else if (user.Email != link.Email) return AuthErrors.InvalidLink;

        user.ConfirmEmail();
        // Uma troca de e-mail cancela tudo o que foi enviado ao endereço antigo.
        await issuer.RevokeAsync(user, except: null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var changed = previousEmail != user.Email;
        if (changed) mailer.Queue(AccountEmail.EmailChangedNotice(previousEmail));
        return new EmailConfirmationResult(changed);
    }

    private async Task<bool> SendAsync(User user, EmailLinkPurpose purpose, CancellationToken cancellationToken)
    {
        if (await issuer.IssueAsync(user, purpose, user.Email, cancellationToken) is not { } message) return false;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        mailer.Queue(message);
        return true;
    }
}

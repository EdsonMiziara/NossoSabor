using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Common;
using NossoSabor.Domain.Common;
using NossoSabor.Domain.Users;

namespace NossoSabor.Application.Accounts;

/// <summary>O que o superadmin faz com as outras contas. A dele é protegida pelo domínio.</summary>
public sealed class AccountService(IUserRepository users, IAccountMailer mailer, IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Só dá permissão a quem confirmou o e-mail: outra pessoa pode ter se cadastrado com o endereço de um conhecido.
    /// Sem o envio de e-mails ligado, ninguém consegue confirmar, e a regra não vale.
    /// </summary>
    public Task<Result<AccountDto>> ChangeRoleAsync(Guid id, ChangeRoleCommand command, CancellationToken cancellationToken = default) =>
        UpdateAsync(id, user =>
        {
            if (mailer.IsEnabled && !user.EmailConfirmed && command.Role != UserRole.Member) return AccountErrors.EmailNotConfirmed;
            user.ChangeRole(command.Role);
            return null;
        }, cancellationToken);

    public Task<Result<AccountDto>> SetBlockedAsync(Guid id, SetBlockedCommand command, CancellationToken cancellationToken = default) =>
        UpdateAsync(id, user =>
        {
            if (command.Blocked) user.Block();
            else user.Unblock();
            return null;
        }, cancellationToken);

    private async Task<Result<AccountDto>> UpdateAsync(Guid id, Func<User, Error?> change, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(new UserId(id), cancellationToken);
        if (user is null) return AccountErrors.NotFound;

        if (change(user) is { } error) return error;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AccountDto.From(user);
    }
}

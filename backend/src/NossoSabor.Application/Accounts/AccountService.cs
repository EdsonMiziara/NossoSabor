using NossoSabor.Application.Common;
using NossoSabor.Domain.Common;
using NossoSabor.Domain.Users;

namespace NossoSabor.Application.Accounts;

/// <summary>O que o superadmin faz com as outras contas. A dele é protegida pelo domínio.</summary>
public sealed class AccountService(IUserRepository users, IUnitOfWork unitOfWork)
{
    public Task<Result<AccountDto>> ChangeRoleAsync(Guid id, ChangeRoleCommand command, CancellationToken cancellationToken = default) =>
        UpdateAsync(id, user => user.ChangeRole(command.Role), cancellationToken);

    public Task<Result<AccountDto>> SetBlockedAsync(Guid id, SetBlockedCommand command, CancellationToken cancellationToken = default) =>
        UpdateAsync(id, user =>
        {
            if (command.Blocked) user.Block();
            else user.Unblock();
        }, cancellationToken);

    private async Task<Result<AccountDto>> UpdateAsync(Guid id, Action<User> change, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(new UserId(id), cancellationToken);
        if (user is null) return AccountErrors.NotFound;

        change(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AccountDto.From(user);
    }
}

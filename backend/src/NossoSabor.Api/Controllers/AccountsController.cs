using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NossoSabor.Api.Web;
using NossoSabor.Application.Accounts;
using NossoSabor.Application.Restaurants;

namespace NossoSabor.Api.Controllers;

/// <summary>Contas e permissões. Só o superadmin entra aqui.</summary>
[Route("api/accounts")]
[Authorize(Roles = Roles.AccountManagers)]
public sealed class AccountsController(IAccountQueries queries, AccountService accounts) : ApiControllerBase
{
    [HttpGet]
    public Task<PagedResult<AccountDto>> List([FromQuery] AccountListQuery query, CancellationToken cancellationToken) =>
        queries.ListAsync(query, cancellationToken);

    [HttpPut("{id:guid}/role")]
    public async Task<ActionResult<AccountDto>> ChangeRole(Guid id, ChangeRoleCommand command, CancellationToken cancellationToken) =>
        FromResult(await accounts.ChangeRoleAsync(id, command, cancellationToken));

    [HttpPut("{id:guid}/blocked")]
    public async Task<ActionResult<AccountDto>> SetBlocked(Guid id, SetBlockedCommand command, CancellationToken cancellationToken) =>
        FromResult(await accounts.SetBlockedAsync(id, command, cancellationToken));
}

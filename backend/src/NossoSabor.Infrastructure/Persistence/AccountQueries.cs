using Microsoft.EntityFrameworkCore;
using NossoSabor.Application.Accounts;
using NossoSabor.Application.Restaurants;
using NossoSabor.Domain.Users;

namespace NossoSabor.Infrastructure.Persistence;

internal sealed class AccountQueries(AppDbContext db) : IAccountQueries
{
    public async Task<IReadOnlyList<AuthorDto>> ListAuthorsAsync(CancellationToken cancellationToken = default) =>
        await db.Users.AsNoTracking()
            .Where(u => (u.Role == UserRole.Admin || u.Role == UserRole.SuperAdmin) && !u.IsBlocked)
            .OrderBy(u => u.CreatedAt).ThenBy(u => u.DisplayName)
            .Select(u => new AuthorDto(
                u.Id.Value, u.DisplayName, u.AvatarUrl, u.Title, u.Bio, u.FavoriteCuisine, u.FavoriteDish, u.InstagramUrl))
            .ToListAsync(cancellationToken);

    public async Task<PagedResult<AccountDto>> ListAsync(AccountListQuery query, CancellationToken cancellationToken = default)
    {
        var users = db.Users.AsNoTracking();

        if (query.Role is { } role)
            users = users.Where(u => u.Role == role);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            users = users.Where(u => u.DisplayName.Contains(term) || ((string)(object)u.Email).Contains(term));
        }

        var total = await users.CountAsync(cancellationToken);
        var page = await users
            .OrderBy(u => u.Role == UserRole.SuperAdmin ? 0 : u.Role == UserRole.Admin ? 1 : u.Role == UserRole.Moderator ? 2 : 3)
            .ThenBy(u => u.DisplayName)
            .ThenBy(u => u.Id)
            .Skip((query.SafePage - 1) * query.SafePageSize)
            .Take(query.SafePageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AccountDto>([.. page.Select(AccountDto.From)], total, query.SafePage, query.SafePageSize);
    }
}

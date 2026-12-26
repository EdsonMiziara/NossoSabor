using NossoSabor.Application.Common;
using NossoSabor.Application.Restaurants;
using NossoSabor.Domain.Users;

namespace NossoSabor.Application.Accounts;

public sealed record ChangeRoleCommand(UserRole Role);

public sealed record SetBlockedCommand(bool Blocked);

public sealed record AccountListQuery(string? Search = null, UserRole? Role = null, int Page = 1, int PageSize = 20)
{
    public const int MaxPageSize = 50;

    public int SafePage => Math.Max(1, Page);
    public int SafePageSize => Math.Clamp(PageSize, 1, MaxPageSize);
}

public sealed record AccountDto(
    Guid Id, string Email, bool EmailConfirmed, string DisplayName, UserRole Role, bool IsBlocked, DateTime CreatedAt)
{
    public static AccountDto From(User user) =>
        new(user.Id.Value, user.Email.Value, user.EmailConfirmed, user.DisplayName, user.Role, user.IsBlocked, user.CreatedAt);
}

/// <summary>O que o site mostra de um autor. Sem e-mail, porque é público.</summary>
public sealed record AuthorDto(
    Guid Id,
    string DisplayName,
    string? AvatarUrl,
    string? Title,
    string? Bio,
    string? FavoriteCuisine,
    string? FavoriteDish,
    string? InstagramUrl);

public interface IAccountQueries
{
    /// <summary>Os admins com a conta ativa, do mais antigo para o mais novo.</summary>
    Task<IReadOnlyList<AuthorDto>> ListAuthorsAsync(CancellationToken cancellationToken = default);

    /// <summary>Quem tem alguma permissão vem primeiro; depois, as contas comuns.</summary>
    Task<PagedResult<AccountDto>> ListAsync(AccountListQuery query, CancellationToken cancellationToken = default);
}

public static class AccountErrors
{
    public static readonly Error NotFound = Error.NotFound("account.not_found", "Conta não encontrada.");

    public static readonly Error EmailNotConfirmed =
        Error.Validation("account.email_not_confirmed", "Esta pessoa ainda não confirmou o e-mail. Peça para ela abrir o link que recebeu.");

    public static readonly Error PhotoNotAllowed =
        Error.Validation("profile.photo_not_allowed", "Contas comuns ainda não têm foto.");
}

using NossoSabor.Domain.Common;

namespace NossoSabor.Domain.Users;

public readonly record struct UserId(Guid Value)
{
    public static UserId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

/// <summary>O que a pessoa conta sobre ela (parameter object para editar).</summary>
public sealed record ProfileDetails(
    string DisplayName,
    string? Title = null,
    string? Bio = null,
    string? FavoriteCuisine = null,
    string? FavoriteDish = null,
    string? InstagramUrl = null,
    string? AvatarUrl = null);

/// <summary>Uma conta do site. O papel (<see cref="UserRole"/>) define o que ela pode fazer.</summary>
public sealed class User : AggregateRoot<UserId>
{
    public const int DisplayNameMaxLength = 80;
    public const int TitleMaxLength = 80;
    public const int BioMaxLength = 600;
    public const int FavoriteMaxLength = 80;
    public const int UrlMaxLength = 1024;

    private User() { } // EF Core

    private User(UserId id, Email email, string displayName, string passwordHash, UserRole role, DateTime createdAt)
    {
        Id = id;
        Email = email;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        Role = role;
        SecurityStamp = Guid.NewGuid();
        CreatedAt = createdAt;
    }

    public Email Email { get; private set; } = null!;

    /// <summary>A pessoa provou que recebe mensagens neste endereço. Não é exigido para entrar.</summary>
    public bool EmailConfirmed { get; private set; }

    public string DisplayName { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public string? AvatarUrl { get; private set; }

    /// <summary>Frase curta que aparece junto do nome, ex.: "Especialista em sobremesas".</summary>
    public string? Title { get; private set; }

    public string? Bio { get; private set; }
    public string? FavoriteCuisine { get; private set; }
    public string? FavoriteDish { get; private set; }
    public string? InstagramUrl { get; private set; }

    public UserRole Role { get; private set; }

    /// <summary>Uma conta bloqueada não entra no site. As avaliações dela continuam publicadas.</summary>
    public bool IsBlocked { get; private set; }

    /// <summary>Vai dentro de cada token. Quando muda, os tokens já emitidos deixam de valer.</summary>
    public Guid SecurityStamp { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public static User Register(Email email, string displayName, string passwordHash, DateTime now) =>
        Create(email, displayName, passwordHash, UserRole.Member, now);

    /// <summary>Autor criado pela configuração do site, nunca pelo cadastro público.</summary>
    public static User RegisterAuthor(Email email, string displayName, string passwordHash, DateTime now)
    {
        var author = Create(email, displayName, passwordHash, UserRole.Admin, now);
        author.ConfirmEmail();
        return author;
    }

    private static User Create(Email email, string displayName, string passwordHash, UserRole role, DateTime now) =>
        new(UserId.New(), email, Guard.Required(displayName, DisplayNameMaxLength, "displayName"),
            Guard.Required(passwordHash, int.MaxValue, "passwordHash"), role, now);

    /// <summary>Troca a senha e encerra as sessões abertas com a antiga.</summary>
    public void ChangePasswordHash(string passwordHash)
    {
        PasswordHash = Guard.Required(passwordHash, int.MaxValue, "passwordHash");
        EndSessions();
    }

    /// <summary>Encerra as sessões da conta em todos os aparelhos.</summary>
    public void EndSessions() => SecurityStamp = Guid.NewGuid();

    public void ChangeRole(UserRole role)
    {
        EnsureIsNotSuperAdmin();
        if (role == UserRole.SuperAdmin || !Enum.IsDefined(role))
            throw new DomainException("role.invalid", "Escolha usuário, moderador ou admin.");

        Role = role;
    }

    /// <summary>Bloqueia a conta e encerra as sessões dela.</summary>
    public void Block()
    {
        EnsureIsNotSuperAdmin();
        IsBlocked = true;
        EndSessions();
    }

    public void Unblock() => IsBlocked = false;

    public void ConfirmEmail() => EmailConfirmed = true;

    /// <summary>O e-mail é o login: a troca encerra as sessões abertas. O endereço novo ainda precisa ser confirmado.</summary>
    public void ChangeEmail(Email email)
    {
        Email = email;
        EmailConfirmed = false;
        EndSessions();
    }

    /// <summary>
    /// Só um admin vira superadmin. Uma conta comum pode ter sido criada por outra pessoa com o e-mail do dono do site,
    /// porque confirmar o e-mail não é obrigatório para entrar.
    /// </summary>
    public void PromoteToSuperAdmin()
    {
        if (Role != UserRole.Admin || IsBlocked)
            throw new DomainException("superadmin.not_admin", "Só um admin com a conta ativa pode virar superadmin.");

        Role = UserRole.SuperAdmin;
    }

    private void EnsureIsNotSuperAdmin()
    {
        if (Role == UserRole.SuperAdmin)
            throw new DomainException("superadmin.protected", "A conta do superadmin não pode ser alterada por aqui.");
    }

    public void UpdateProfile(ProfileDetails details)
    {
        DisplayName = Guard.Required(details.DisplayName, DisplayNameMaxLength, "displayName");
        Title = Guard.Optional(details.Title, TitleMaxLength, "title");
        Bio = Guard.Optional(details.Bio, BioMaxLength, "bio");
        FavoriteCuisine = Guard.Optional(details.FavoriteCuisine, FavoriteMaxLength, "favoriteCuisine");
        FavoriteDish = Guard.Optional(details.FavoriteDish, FavoriteMaxLength, "favoriteDish");
        InstagramUrl = Guard.OptionalUrl(details.InstagramUrl, UrlMaxLength, "instagramUrl");
        AvatarUrl = Guard.OptionalUrl(details.AvatarUrl, UrlMaxLength, "avatarUrl");
    }
}

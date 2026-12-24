using NossoSabor.Domain.Common;

namespace NossoSabor.Domain.Users;

public readonly record struct UserId(Guid Value)
{
    public static UserId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

/// <summary>Um dos autores do blog. Apenas autores podem publicar avaliações.</summary>
public sealed class User : AggregateRoot<UserId>
{
    public const int DisplayNameMaxLength = 80;
    public const int AvatarUrlMaxLength = 1024;

    private User() { } // EF Core

    private User(UserId id, Email email, string displayName, string passwordHash, DateTime createdAt)
    {
        Id = id;
        Email = email;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        SecurityStamp = Guid.NewGuid();
        CreatedAt = createdAt;
    }

    public Email Email { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public string? AvatarUrl { get; private set; }

    /// <summary>Vai dentro de cada token. Quando muda, os tokens já emitidos deixam de valer.</summary>
    public Guid SecurityStamp { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public static User Register(Email email, string displayName, string passwordHash, DateTime now) =>
        new(UserId.New(), email, Guard.Required(displayName, DisplayNameMaxLength, "displayName"),
            Guard.Required(passwordHash, int.MaxValue, "passwordHash"), now);

    /// <summary>Troca a senha e encerra as sessões abertas com a antiga.</summary>
    public void ChangePasswordHash(string passwordHash)
    {
        PasswordHash = Guard.Required(passwordHash, int.MaxValue, "passwordHash");
        EndSessions();
    }

    /// <summary>Encerra as sessões do autor em todos os aparelhos.</summary>
    public void EndSessions() => SecurityStamp = Guid.NewGuid();

    public void UpdateProfile(string displayName, string? avatarUrl)
    {
        DisplayName = Guard.Required(displayName, DisplayNameMaxLength, "displayName");
        AvatarUrl = Guard.OptionalUrl(avatarUrl, AvatarUrlMaxLength, "avatarUrl");
    }
}

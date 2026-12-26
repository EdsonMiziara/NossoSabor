namespace NossoSabor.Domain.Users;

public enum EmailLinkPurpose
{
    ConfirmEmail,
    ChangeEmail,
    ResetPassword,
}

/// <summary>
/// Um link enviado por e-mail, que vale uma vez e por pouco tempo. Só o hash do código fica guardado: quem ler o banco
/// não consegue montar o link.
/// </summary>
public sealed class EmailLink
{
    public const int CodeHashLength = 64;

    /// <summary>Espera mínima entre dois envios iguais, para ninguém encher a caixa de entrada de outra pessoa.</summary>
    public static readonly TimeSpan ResendInterval = TimeSpan.FromMinutes(2);

    private EmailLink() { } // EF Core

    public EmailLink(User user, EmailLinkPurpose purpose, Email email, string codeHash, DateTime now)
    {
        CodeHash = codeHash;
        UserId = user.Id;
        Purpose = purpose;
        Email = email;
        CreatedAt = now;
        ExpiresAt = now + LifetimeOf(purpose);
    }

    public string CodeHash { get; private set; } = null!;
    public UserId UserId { get; private set; }
    public EmailLinkPurpose Purpose { get; private set; }

    /// <summary>Para onde o link foi. Na troca de e-mail, é o endereço novo.</summary>
    public Email Email { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    public bool IsExpired(DateTime now) => now >= ExpiresAt;

    public bool WasJustSentTo(Email email, DateTime now) => Email == email && now < CreatedAt + ResendInterval;

    public static TimeSpan LifetimeOf(EmailLinkPurpose purpose) =>
        purpose == EmailLinkPurpose.ResetPassword ? TimeSpan.FromHours(1) : TimeSpan.FromHours(24);
}

public interface IEmailLinkRepository
{
    Task<EmailLink?> FindAsync(string codeHash, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EmailLink>> ListByUserAsync(UserId userId, CancellationToken cancellationToken = default);
    void Add(EmailLink link);
    void Remove(IEnumerable<EmailLink> links);
}

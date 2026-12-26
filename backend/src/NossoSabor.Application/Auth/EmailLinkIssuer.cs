using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using NossoSabor.Application.Abstractions;
using NossoSabor.Domain.Users;

namespace NossoSabor.Application.Auth;

/// <summary>Cria e localiza os links enviados por e-mail.</summary>
public sealed class EmailLinkIssuer(IEmailLinkRepository links, TimeProvider clock)
{
    private const int CodeBytes = 32;

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>
    /// Troca o link anterior do mesmo tipo por um novo e devolve o e-mail a enviar depois de salvar.
    /// Devolve null se um igual acabou de ser enviado.
    /// </summary>
    public async Task<AccountEmail?> IssueAsync(User user, EmailLinkPurpose purpose, Email to, CancellationToken cancellationToken)
    {
        var previous = (await links.ListByUserAsync(user.Id, cancellationToken)).Where(l => l.Purpose == purpose).ToList();
        if (previous.Exists(l => l.WasJustSentTo(to, Now))) return null;

        links.Remove(previous);
        var code = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(CodeBytes));
        links.Add(new EmailLink(user, purpose, to, HashOf(code), Now));
        return AccountEmail.WithLink(purpose, to, code);
    }

    public async Task<EmailLink?> FindValidAsync(string? code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var link = await links.FindAsync(HashOf(code), cancellationToken);
        return link is null || link.IsExpired(Now) ? null : link;
    }

    /// <summary>Cancela os links da conta, menos os do tipo informado.</summary>
    public async Task RevokeAsync(User user, EmailLinkPurpose? except, CancellationToken cancellationToken) =>
        links.Remove((await links.ListByUserAsync(user.Id, cancellationToken)).Where(l => l.Purpose != except));

    private static string HashOf(string code) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));
}

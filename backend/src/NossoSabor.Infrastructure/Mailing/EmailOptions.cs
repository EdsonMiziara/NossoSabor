using System.Net.Mail;

namespace NossoSabor.Infrastructure.Mailing;

public sealed class EmailOptions
{
    public const string Section = "Email";

    /// <summary>Chave da API do Resend (https://resend.com/api-keys). É segredo. Vazia desliga o envio.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Remetente, em um domínio verificado no Resend. Ex.: "Nosso Sabor &lt;conta@exemplo.com&gt;".</summary>
    public string From { get; set; } = string.Empty;

    /// <summary>Endereço do site, para montar os links.</summary>
    public string SiteUrl { get; set; } = string.Empty;

    public bool IsEnabled => ApiKey.Length > 0;

    public bool IsValid => !IsEnabled
        || (MailAddress.TryCreate(From, out _)
            && Uri.TryCreate(SiteUrl, UriKind.Absolute, out var site)
            && (site.Scheme == Uri.UriSchemeHttps || site.IsLoopback));
}

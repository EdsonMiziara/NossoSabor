using System.Net;
using NossoSabor.Application.Abstractions;
using NossoSabor.Domain.Users;

namespace NossoSabor.Infrastructure.Mailing;

/// <summary>O texto de cada e-mail, em HTML e em texto simples.</summary>
internal sealed record AccountEmailTemplate(string Subject, string Text, string Html)
{
    private const string IgnoreNotice = "Se não foi você quem pediu, ignore este e-mail: nada muda.";

    public static AccountEmailTemplate For(AccountEmail email, string siteUrl)
    {
        var site = siteUrl.TrimEnd('/');
        // O código vai depois do "#", que o navegador não manda para o servidor nem para outros sites.
        return email.Purpose switch
        {
            EmailLinkPurpose.ConfirmEmail => Create("Confirme seu e-mail",
                "Falta só confirmar que este e-mail é seu para completar o cadastro no Nosso Sabor.",
                ("Confirmar e-mail", $"{site}/confirmar-email#{email.Code}"), $"O link vale por 24 horas. {IgnoreNotice}"),
            EmailLinkPurpose.ChangeEmail => Create("Confirme seu novo e-mail",
                "Confirme que este é o novo e-mail da sua conta no Nosso Sabor. Até lá, o login continua com o antigo.",
                ("Usar este e-mail", $"{site}/confirmar-email#{email.Code}"), $"O link vale por 24 horas. {IgnoreNotice}"),
            EmailLinkPurpose.ResetPassword => Create("Crie uma nova senha",
                "Recebemos um pedido para trocar a senha da sua conta no Nosso Sabor.",
                ("Criar nova senha", $"{site}/nova-senha#{email.Code}"), $"O link vale por 1 hora e só pode ser usado uma vez. {IgnoreNotice}"),
            _ => Create("O e-mail da sua conta mudou",
                "O login da sua conta no Nosso Sabor passou para outro e-mail, e este deixou de valer.",
                ("Falar com a gente", $"{site}/contato"), "Se foi você, está tudo certo. Se não foi, avise a gente pelo site."),
        };
    }

    private static AccountEmailTemplate Create(string title, string intro, (string Label, string Url) action, string note)
    {
        var url = WebUtility.HtmlEncode(action.Url);
        var html = $"""
            <!doctype html>
            <html lang="pt-BR">
            <body style="margin:0;padding:24px;background:#faf6f1;font-family:Arial,sans-serif;color:#2b2320">
            <div style="max-width:480px;margin:0 auto;padding:32px;background:#ffffff;border-radius:12px">
            <h1 style="margin:0 0 16px;font-size:22px">{title}</h1>
            <p style="margin:0 0 24px;font-size:16px;line-height:1.5">{intro}</p>
            <p style="margin:0 0 24px"><a href="{url}" style="display:inline-block;padding:12px 20px;background:#a8321f;color:#ffffff;border-radius:8px;text-decoration:none;font-weight:bold">{action.Label}</a></p>
            <p style="margin:0 0 16px;font-size:14px;line-height:1.5;color:#6b5f59">{note}</p>
            <p style="margin:0;font-size:13px;line-height:1.5;color:#6b5f59;word-break:break-all">Se o botão não abrir, copie este endereço: {url}</p>
            </div>
            </body>
            </html>
            """;
        return new AccountEmailTemplate($"{title} | Nosso Sabor", $"{intro}\n\n{action.Label}: {action.Url}\n\n{note}\n", html);
    }
}

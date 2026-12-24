using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NossoSabor.Application.Abstractions;

namespace NossoSabor.Infrastructure.Publishing;

public sealed class SitePublishingOptions
{
    public const string Section = "SitePublishing";

    /// <summary>
    /// Deploy Hook da Vercel (https://vercel.com/docs/deploy-hooks). Vazio desliga o aviso.
    /// É segredo: quem tem o endereço consegue republicar o site.
    /// </summary>
    public string DeployHookUrl { get; set; } = string.Empty;

    public bool IsValid => DeployHookUrl.Length == 0
        || (Uri.TryCreate(DeployHookUrl, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps);
}

/// <summary>Avisa a Vercel para refazer o site. Nunca escreve o endereço do Deploy Hook no log.</summary>
internal sealed class VercelSitePublisher(
    HttpClient http, IOptions<SitePublishingOptions> options, ILogger<VercelSitePublisher> logger) : ISitePublisher
{
    public async Task RequestRebuildAsync()
    {
        var hook = options.Value.DeployHookUrl;
        if (hook.Length == 0) return;

        try
        {
            using var response = await http.PostAsync(new Uri(hook), content: null);
            if (!response.IsSuccessStatusCode)
                logger.RebuildRejected((int)response.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            logger.RebuildFailed(ex);
        }
    }
}

internal static partial class PublishingLog
{
    [LoggerMessage(Level = LogLevel.Error, Message = "A Vercel recusou o pedido para refazer o site ({StatusCode}).")]
    public static partial void RebuildRejected(this ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Falha ao pedir para a Vercel refazer o site.")]
    public static partial void RebuildFailed(this ILogger logger, Exception exception);
}

using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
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

/// <summary>
/// Avisa a Vercel para refazer o site, fora do pedido, para salvar não esperar por ela.
/// Nunca escreve o endereço do Deploy Hook no log.
/// </summary>
internal sealed class VercelSitePublisher(
    IHttpClientFactory httpClients, IOptions<SitePublishingOptions> options, ILogger<VercelSitePublisher> logger)
    : BackgroundService, ISitePublisher
{
    public const string HttpClientName = "vercel";

    private const int MaxAttempts = 2;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    // Um aviso na espera basta: a Vercel lê todo o conteúdo quando refaz o site.
    private readonly Channel<bool> _pending = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    public void RequestRebuild()
    {
        if (options.Value.DeployHookUrl.Length > 0) _pending.Writer.TryWrite(true);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var _ in _pending.Reader.ReadAllAsync(stoppingToken))
        {
            // Se a resposta só demorou, repetir pode refazer o site duas vezes, o que não faz mal.
            for (var attempt = 1; !await TrySendAsync(stoppingToken) && attempt < MaxAttempts; attempt++)
                await Task.Delay(RetryDelay, stoppingToken);
        }
    }

    private async Task<bool> TrySendAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var http = httpClients.CreateClient(HttpClientName);
            using var response = await http.PostAsync(new Uri(options.Value.DeployHookUrl), content: null, stoppingToken);
            if (response.IsSuccessStatusCode) return true;

            logger.RebuildRejected((int)response.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && !stoppingToken.IsCancellationRequested)
        {
            logger.RebuildFailed(ex);
        }
        return false;
    }
}

internal static partial class PublishingLog
{
    [LoggerMessage(Level = LogLevel.Error, Message = "A Vercel recusou o pedido para refazer o site ({StatusCode}).")]
    public static partial void RebuildRejected(this ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Falha ao pedir para a Vercel refazer o site.")]
    public static partial void RebuildFailed(this ILogger logger, Exception exception);
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NossoSabor.Application.Abstractions;

namespace NossoSabor.Infrastructure.Mailing;

/// <summary>
/// Envia pela API do Resend (https://resend.com/docs/api-reference/emails/send-email), um e-mail de cada vez e fora
/// do pedido. A fila fica na memória: se a API reiniciar no meio, a pessoa pede outro link.
/// Nunca escreve no log a chave, o destinatário ou o link.
/// </summary>
internal sealed class ResendMailer(
    IHttpClientFactory httpClients, IOptions<EmailOptions> options, ILogger<ResendMailer> logger) : BackgroundService, IAccountMailer
{
    public const string HttpClientName = "resend";

    private const int MaxQueued = 100;
    private const int MaxAttempts = 2;

    private static readonly Uri Endpoint = new("https://api.resend.com/emails");
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    private readonly Channel<AccountEmail> _queue = Channel.CreateBounded<AccountEmail>(MaxQueued);

    public bool IsEnabled => options.Value.IsEnabled;

    public void Queue(AccountEmail email)
    {
        if (IsEnabled && !_queue.Writer.TryWrite(email)) logger.QueueFull();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            for (var attempt = 1; !await TrySendAsync(email, stoppingToken) && attempt < MaxAttempts; attempt++)
                await Task.Delay(RetryDelay, stoppingToken);
        }
    }

    /// <summary>Falso se vale a pena tentar de novo.</summary>
    private async Task<bool> TrySendAsync(AccountEmail email, CancellationToken stoppingToken)
    {
        var template = AccountEmailTemplate.For(email, options.Value.SiteUrl);
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", options.Value.ApiKey) },
            Content = JsonContent.Create(new
            {
                from = options.Value.From,
                to = new[] { email.To.Value },
                subject = template.Subject,
                html = template.Html,
                text = template.Text,
            }),
        };

        try
        {
            using var http = httpClients.CreateClient(HttpClientName);
            using var response = await http.SendAsync(request, stoppingToken);
            if (response.IsSuccessStatusCode) return true;

            logger.EmailRejected((int)response.StatusCode);
            return response.StatusCode != HttpStatusCode.TooManyRequests && (int)response.StatusCode < 500;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && !stoppingToken.IsCancellationRequested)
        {
            logger.EmailFailed(ex);
            return false;
        }
    }
}

internal static partial class EmailLog
{
    [LoggerMessage(Level = LogLevel.Error, Message = "O Resend recusou um e-mail ({StatusCode}). O motivo aparece em https://resend.com/logs.")]
    public static partial void EmailRejected(this ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Falha ao enviar um e-mail.")]
    public static partial void EmailFailed(this ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "A fila de e-mails está cheia. Um e-mail não foi enviado.")]
    public static partial void QueueFull(this ILogger logger);
}

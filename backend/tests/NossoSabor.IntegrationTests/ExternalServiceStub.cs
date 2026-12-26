using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;

namespace NossoSabor.IntegrationTests;

/// <summary>Fica no lugar da internet: guarda o que a API enviou e responde o que o teste mandar.</summary>
public sealed class ExternalServiceStub(Func<SentRequest, HttpResponseMessage> respond) : HttpMessageHandler
{
    private readonly ConcurrentQueue<SentRequest> _requests = new();

    public ExternalServiceStub(HttpStatusCode status, string body = "{}")
        : this(_ => new HttpResponseMessage(status) { Content = new StringContent(body) }) { }

    public IReadOnlyList<SentRequest> Requests => [.. _requests];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var sent = new SentRequest(
            request.Method, request.RequestUri!, request.Headers.UserAgent.ToString(), await ReadFormAsync(request.Content, cancellationToken),
            request.Headers.Authorization?.ToString(), request.Content is JsonContent json ? await json.ReadAsStringAsync(cancellationToken) : null);
        _requests.Enqueue(sent);
        return respond(sent);
    }

    private static async Task<IReadOnlyDictionary<string, string>> ReadFormAsync(HttpContent? content, CancellationToken cancellationToken)
    {
        var fields = new Dictionary<string, string>();
        if (content is not MultipartFormDataContent form) return fields;

        foreach (var part in form)
            fields[part.Headers.ContentDisposition!.Name!.Trim('"')] = await part.ReadAsStringAsync(cancellationToken);
        return fields;
    }
}

public sealed record SentRequest(HttpMethod Method, Uri Url, string UserAgent, IReadOnlyDictionary<string, string> Form,
    string? Authorization = null, string? Json = null);

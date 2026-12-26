using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NossoSabor.Application.Auth;

namespace NossoSabor.IntegrationTests;

/// <summary>Sessões revogadas, limite de login e cabeçalhos de proteção.</summary>
public sealed class SecurityTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const int LoginsPerMinute = 5;

    [Fact]
    public async Task Sessao_AposTrocarASenhaESair_DeixaDeValer()
    {
        var client = factory.CreateVisitorClient();
        var first = await ReadSessionAsync(await client.PostAsJsonAsync(
            "/api/auth/login", new LoginCommand(ApiFactory.AuthorEmail, factory.AuthorPassword)));
        Assert.Equal(HttpStatusCode.OK, await StatusOfMeAsync(client, first));

        var second = await ReadSessionAsync(await SendAsync(client, first, HttpMethod.Post, "/api/auth/change-password",
            new ChangePasswordCommand(factory.AuthorPassword, "outra-senha-de-teste")));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfMeAsync(client, first));
        Assert.Equal(HttpStatusCode.OK, await StatusOfMeAsync(client, second));

        await SendAsync(client, second, HttpMethod.Post, "/api/auth/logout");
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfMeAsync(client, second));
    }

    [Theory]
    [InlineData(false, "{0}")]             // sem proxy, o cabeçalho é ignorado
    [InlineData(true, "{0}, 203.0.113.7")] // atrás do proxy, só vale o último IP, que é ele quem escreve
    public async Task Login_ComIpInventadoNoCabecalho_NaoEscapaDoLimite(bool behindProxy, string forwardedFor)
    {
        var client = CreateClient(behindProxy);

        for (var i = 0; i < LoginsPerMinute; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, await TryLoginAsync(client, FakeIp(i)));

        Assert.Equal(HttpStatusCode.TooManyRequests, await TryLoginAsync(client, FakeIp(LoginsPerMinute)));

        string FakeIp(int i) => forwardedFor.Replace("{0}", $"198.51.100.{i}", StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_AtrasDoProxy_LimitaCadaVisitanteSeparadamente()
    {
        var client = CreateClient(behindProxy: true);
        for (var i = 0; i <= LoginsPerMinute; i++) await TryLoginAsync(client, "203.0.113.7");

        Assert.Equal(HttpStatusCode.Unauthorized, await TryLoginAsync(client, "203.0.113.8"));
    }

    [Theory]
    [InlineData("/api/stats")]
    [InlineData("/seed/cobbos-cafe.jpg")]
    public async Task Respostas_ProibemAdivinharOTipoDoArquivo(string path)
    {
        var response = await factory.CreateVisitorClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
    }

    private HttpClient CreateClient(bool behindProxy) =>
        factory.WithWebHostBuilder(builder => builder.UseSetting("ReverseProxy:Enabled", behindProxy.ToString()))
            .CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static async Task<HttpStatusCode> TryLoginAsync(HttpClient client, string forwardedFor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginCommand("ninguem@exemplo.com", "senha-errada")),
            Headers = { { "X-Forwarded-For", forwardedFor }, { "X-Forwarded-Proto", "https" } },
        };
        return (await client.SendAsync(request)).StatusCode;
    }

    private static async Task<HttpStatusCode> StatusOfMeAsync(HttpClient client, AuthResult session) =>
        (await SendAsync(client, session, HttpMethod.Get, "/api/auth/me")).StatusCode;

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, AuthResult session, HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private static async Task<AuthResult> ReadSessionAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResult>(TestData.Json))!;
    }
}

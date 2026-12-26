using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NossoSabor.Application.Auth;

namespace NossoSabor.IntegrationTests;

/// <summary>Confirmação de e-mail e "esqueci minha senha", com o banco de verdade e o Resend simulado.</summary>
public sealed partial class EmailLinkTests(ApiFactory factory) : IClassFixture<ApiFactory>, IDisposable
{
    private const string Password = "senha-de-teste";
    private const string NewPassword = "outra-senha-de-teste";
    private const string ApiKey = "chave-secreta-do-resend";
    private const string From = "Nosso Sabor <conta@exemplo.com>";

    private readonly ExternalServiceStub _resend = new(HttpStatusCode.OK);

    public void Dispose() => _resend.Dispose();

    [Fact]
    public async Task Cadastro_EnviaOLinkQueConfirmaOEmail()
    {
        using var api = CreateApi(_resend);
        var (person, account) = await RegisterAsync(api);
        Assert.False(account.EmailConfirmed);

        var message = await NextEmailAsync(_resend, 1);
        Assert.Equal((From, account.Email), (message.From, message.To));
        Assert.Contains("https://site.exemplo.com/confirmar-email#", message.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Pessoa Comum", message.Text + message.Html, StringComparison.Ordinal);
        Assert.Equal($"Bearer {ApiKey}", _resend.Requests[0].Authorization);

        (await Visitor(api).PostAsJsonAsync("/api/auth/confirm-email", new EmailCodeCommand(message.Code))).EnsureSuccessStatusCode();

        Assert.True((await person.GetFromJsonAsync<UserDto>("/api/auth/me", TestData.Json))!.EmailConfirmed);
        await (await Visitor(api).PostAsJsonAsync("/api/auth/confirm-email", new EmailCodeCommand(message.Code)))
            .AssertProblemAsync(HttpStatusCode.BadRequest, "auth.invalid_link");
    }

    [Fact]
    public async Task EsqueciASenha_TrocaASenhaEDerrubaASessao()
    {
        using var api = CreateApi(_resend);
        var (person, account) = await RegisterAsync(api);
        var visitor = Visitor(api);

        var known = await visitor.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordCommand(account.Email));
        var unknown = await visitor.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordCommand("ninguem@exemplo.com"));
        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (known.StatusCode, unknown.StatusCode));

        var message = await NextEmailAsync(_resend, 2);
        Assert.Contains("https://site.exemplo.com/nova-senha#", message.Text, StringComparison.Ordinal);
        var reset = new ResetPasswordCommand(message.Code, NewPassword);
        Assert.Equal(HttpStatusCode.NoContent, (await visitor.PostAsJsonAsync("/api/auth/reset-password", reset)).StatusCode);
        await (await visitor.PostAsJsonAsync("/api/auth/reset-password", reset))
            .AssertProblemAsync(HttpStatusCode.BadRequest, "auth.invalid_link");

        Assert.Equal(HttpStatusCode.Unauthorized, (await person.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await visitor.PostAsJsonAsync("/api/auth/login", new LoginCommand(account.Email, Password))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await visitor.PostAsJsonAsync("/api/auth/login", new LoginCommand(account.Email, NewPassword))).StatusCode);
        Assert.Equal(2, _resend.Requests.Count);
    }

    [Fact]
    public async Task TrocaDeEmail_MantemOLoginAntigoAteAbrirOLink()
    {
        using var api = CreateApi(_resend);
        var (person, account) = await RegisterAsync(api);
        var newEmail = NewEmail();

        (await person.PostAsJsonAsync("/api/auth/change-email", new ChangeEmailCommand(Password, newEmail))).EnsureSuccessStatusCode();
        Assert.Equal(account.Email, (await person.GetFromJsonAsync<UserDto>("/api/auth/me", TestData.Json))!.Email);

        var message = await NextEmailAsync(_resend, 2);
        Assert.Equal(newEmail, message.To);
        var confirmed = await Visitor(api).PostAsJsonAsync("/api/auth/confirm-email", new EmailCodeCommand(message.Code));
        Assert.True((await confirmed.Content.ReadFromJsonAsync<EmailConfirmationResult>())!.EmailChanged);

        Assert.Equal(HttpStatusCode.Unauthorized, (await person.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await Visitor(api).PostAsJsonAsync("/api/auth/login", new LoginCommand(newEmail, Password))).StatusCode);
        Assert.Equal(account.Email, (await NextEmailAsync(_resend, 3)).To);
    }

    [Fact]
    public async Task SemServicoConfigurado_CadastroFuncionaEOsLinksFicamIndisponiveis()
    {
        using var api = CreateApi(_resend, apiKey: "");
        var (person, account) = await RegisterAsync(api);

        await (await person.PostAsync("/api/auth/resend-confirmation", null))
            .AssertProblemAsync(HttpStatusCode.ServiceUnavailable, "auth.email_unavailable");
        await (await Visitor(api).PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordCommand(account.Email)))
            .AssertProblemAsync(HttpStatusCode.ServiceUnavailable, "auth.email_unavailable");
        Assert.Empty(_resend.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, 1)]
    [InlineData(HttpStatusCode.InternalServerError, 2)]
    public async Task ResendComProblema_MantemOCadastroERegistraSemSegredos(HttpStatusCode status, int attempts)
    {
        var resend = new ExternalServiceStub(status);
        using var log = new LogRecorder();
        using var api = CreateApi(resend, log: log);

        var (_, account) = await RegisterAsync(api);
        var message = await NextEmailAsync(resend, attempts);
        await WaitUntilAsync(() => log.Text.Split("recusou um e-mail").Length > attempts);

        Assert.DoesNotContain(ApiKey, log.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(message.Code, log.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(account.Email, log.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PedidosDeEmail_EmSequencia_ParamNoLimite()
    {
        using var api = CreateApi(_resend);
        var visitor = Visitor(api);
        for (var i = 0; i < 10; i++)
            await visitor.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordCommand("ninguem@exemplo.com"));

        var response = await visitor.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordCommand("ninguem@exemplo.com"));

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    private sealed record Message(string From, string To, string Text, string Html)
    {
        public string Code => CodePattern().Match(Text).Groups[1].Value;
    }

    [GeneratedRegex(@"#(\S+)")]
    private static partial Regex CodePattern();

    private static string NewEmail() => $"{Guid.NewGuid():N}@exemplo.com";

    private WebApplicationFactory<Program> CreateApi(ExternalServiceStub resend, string apiKey = ApiKey, LogRecorder? log = null) =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Email:ApiKey", apiKey);
            builder.UseSetting("Email:From", From);
            builder.UseSetting("Email:SiteUrl", "https://site.exemplo.com/");
            if (log is not null)
            {
                builder.UseSetting("Logging:LogLevel:Default", "Trace");
                builder.ConfigureLogging(logging => logging.AddProvider(log));
            }
            builder.ConfigureTestServices(services => services.ConfigureHttpClientDefaults(http =>
                http.ConfigurePrimaryHttpMessageHandler(() => resend)));
        });

    private static HttpClient Visitor(WebApplicationFactory<Program> api) =>
        api.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static async Task<(HttpClient Client, UserDto Account)> RegisterAsync(WebApplicationFactory<Program> api)
    {
        var client = Visitor(api);
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterCommand("Pessoa Comum", NewEmail(), Password));
        response.EnsureSuccessStatusCode();
        var session = (await response.Content.ReadFromJsonAsync<AuthResult>(TestData.Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        return (client, session.User);
    }

    /// <summary>O envio acontece fora do pedido: espera o e-mail de número <paramref name="count"/>.</summary>
    private static async Task<Message> NextEmailAsync(ExternalServiceStub resend, int count)
    {
        await WaitUntilAsync(() => resend.Requests.Count >= count);
        var request = resend.Requests[count - 1];
        Assert.Equal("https://api.resend.com/emails", request.Url.ToString());

        using var json = JsonDocument.Parse(request.Json!);
        string Read(string name) => json.RootElement.GetProperty(name).GetString()!;
        return new Message(Read("from"), json.RootElement.GetProperty("to")[0].GetString()!, Read("text"), Read("html"));
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "O e-mail não foi enviado a tempo.");
            await Task.Delay(50);
        }
    }
}

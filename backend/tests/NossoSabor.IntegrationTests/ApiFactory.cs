using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NossoSabor.Application.Auth;
using NossoSabor.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace NossoSabor.IntegrationTests;

/// <summary>
/// Sobe a API de verdade em um banco descartável: LocalDB no Windows (não precisa de Docker)
/// e um contêiner do SQL Server nos outros sistemas, como o do GitHub Actions.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AuthorEmail = "autor@exemplo.com";
    public const string AuthorName = "Autor de Teste";

    private static readonly WebApplicationFactoryClientOptions HttpsClient = new() { BaseAddress = new Uri("https://localhost") };

    // Igual em todas as APIs do teste, para o mesmo token valer em todas.
    private readonly string _jwtKey = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
    private readonly string _databaseName = $"NossoSabor_Tests_{Guid.NewGuid():N}";
    private MsSqlContainer? _container;
    private string? _authorToken;

    public string AuthorPassword { get; } = Guid.NewGuid().ToString("N");

    /// <summary>Pasta temporária das fotos, para os testes não gravarem no wwwroot.</summary>
    public string UploadsPath { get; } = Path.Combine(Path.GetTempPath(), $"nossosabor-tests-{Guid.NewGuid():N}");

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        if (OperatingSystem.IsWindows())
        {
            ConnectionString =
                $@"Server=(localdb)\MSSQLLocalDB;Database={_databaseName};Trusted_Connection=True;TrustServerCertificate=True";
            return;
        }

        _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
        await _container.StartAsync();
        ConnectionString = _container.GetConnectionString();
    }

    public HttpClient CreateVisitorClient() => CreateClient(HttpsClient);

    /// <summary>Cliente já autenticado, em uma API sem serviços externos configurados.</summary>
    public Task<HttpClient> CreateAuthorClientAsync() => AuthenticateAsync(CreateVisitorClient());

    /// <summary>Cliente já autenticado, em uma API com outras configurações e a internet simulada.</summary>
    public Task<HttpClient> CreateAuthorClientAsync(ExternalServiceStub externalService, params (string Key, string Value)[] settings) =>
        CreateAuthorClientAsync(externalService, log: null, settings);

    public Task<HttpClient> CreateAuthorClientAsync(
        ExternalServiceStub externalService, LogRecorder? log, params (string Key, string Value)[] settings)
    {
        var api = WithWebHostBuilder(builder =>
        {
            foreach (var (key, value) in settings) builder.UseSetting(key, value);
            if (log is not null) builder.ConfigureLogging(logging => logging.AddProvider(log));
            builder.ConfigureTestServices(services => services.ConfigureHttpClientDefaults(http =>
                http.ConfigurePrimaryHttpMessageHandler(() => externalService)));
        });
        return AuthenticateAsync(api.CreateClient(HttpsClient));
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
        else
        {
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options;
            await using var db = new AppDbContext(options);
            await db.Database.EnsureDeletedAsync();
        }

        if (Directory.Exists(UploadsPath)) Directory.Delete(UploadsPath, recursive: true);

        await DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Ambiente próprio, para não ler o appsettings.Development.json de quem está rodando.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Jwt:Key", _jwtKey);
        builder.UseSetting("Storage:Local:RootPath", UploadsPath);
        builder.UseSetting("Seed:DemoData", "true");
        builder.UseSetting("Seed:Users:0:Email", AuthorEmail);
        builder.UseSetting("Seed:Users:0:DisplayName", AuthorName);
        builder.UseSetting("Seed:Users:0:Password", AuthorPassword);
    }

    /// <summary>O token é reaproveitado porque a API limita os logins por minuto.</summary>
    private async Task<HttpClient> AuthenticateAsync(HttpClient client)
    {
        _authorToken ??= await LoginAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _authorToken);
        return client;
    }

    private async Task<string> LoginAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand(AuthorEmail, AuthorPassword));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResult>(TestData.Json))!.Token;
    }
}

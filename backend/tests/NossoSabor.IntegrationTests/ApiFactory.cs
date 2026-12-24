using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using NossoSabor.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace NossoSabor.IntegrationTests;

/// <summary>
/// Sobe a API de verdade em um banco descartável: LocalDB no Windows (não precisa de Docker)
/// e um contêiner do SQL Server nos outros sistemas, como o do GitHub Actions.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _databaseName = $"NossoSabor_Tests_{Guid.NewGuid():N}";
    private MsSqlContainer? _container;
    private string _connectionString = string.Empty;

    public async Task InitializeAsync()
    {
        if (OperatingSystem.IsWindows())
        {
            _connectionString =
                $@"Server=(localdb)\MSSQLLocalDB;Database={_databaseName};Trusted_Connection=True;TrustServerCertificate=True";
            return;
        }

        _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
        await _container.StartAsync();
        _connectionString = _container.GetConnectionString();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
        else
        {
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(_connectionString).Options;
            await using var db = new AppDbContext(options);
            await db.Database.EnsureDeletedAsync();
        }

        await DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Ambiente próprio, para não ler o appsettings.Development.json de quem está rodando.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("Jwt:Key", Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
        builder.UseSetting("Seed:DemoData", "true");
    }
}

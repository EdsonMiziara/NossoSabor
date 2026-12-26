using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NossoSabor.Domain.Users;
using NossoSabor.Infrastructure.Persistence;

namespace NossoSabor.IntegrationTests;

/// <summary>As migrations novas precisam funcionar em um banco que já tem dados.</summary>
public sealed class MigrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Migrate_BancoDaPrimeiraVersaoComDados_MantemOsRestaurantes()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(factory.ConnectionString).Options;
        await using var db = new AppDbContext(options);
        await db.GetService<IMigrator>().MigrateAsync("InitialCreate");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Users (Id, Email, DisplayName, PasswordHash, CreatedAt)
            VALUES (NEWID(), 'antigo@exemplo.com', 'Antigo', 'hash', SYSUTCDATETIME());
            INSERT INTO Restaurants (Id, Name, Slug, Summary, CreatedAt, UpdatedAt)
            VALUES (NEWID(), 'Antigo', 'antigo', 'Resumo', SYSUTCDATETIME(), SYSUTCDATETIME());
            """);

        await db.GetService<IMigrator>().MigrateAsync("RestaurantVisitTypeAddedByAndJointReview");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Users (Id, Email, DisplayName, PasswordHash, CreatedAt)
            VALUES (NEWID(), 'comum@exemplo.com', 'Comum', 'hash', SYSUTCDATETIME());
            """);

        await db.Database.MigrateAsync();

        var restaurant = await db.Restaurants.SingleAsync();
        Assert.Equal("Antigo", restaurant.Name);
        Assert.Null(restaurant.Coordinates);
        Assert.Equal((null, null, null), (restaurant.VisitType, restaurant.AddedById, restaurant.JointReview));
        var author = await db.Users.SingleAsync(u => u.DisplayName == "Antigo");
        Assert.Equal(("Antigo", UserRole.Admin, false), (author.DisplayName, author.Role, author.IsBlocked));
        // Os autores de antes não precisam confirmar; quem se cadastrou sozinho, sim.
        Assert.True(author.EmailConfirmed);
        Assert.False((await db.Users.SingleAsync(u => u.DisplayName == "Comum")).EmailConfirmed);
    }

    [Fact]
    public async Task Inicio_ComMigracaoAutomaticaDesligadaEBancoDesatualizado_ParaComAviso()
    {
        await using var api = new ApiFactory();
        await api.InitializeAsync();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            api.WithWebHostBuilder(builder => builder.UseSetting("Seed:MigrateOnStartup", "false")).CreateClient());

        Assert.Contains("Aplique as migrations", exception.Message, StringComparison.Ordinal);
    }
}

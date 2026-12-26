using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NossoSabor.Application.Abstractions;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Domain.Users;

namespace NossoSabor.Infrastructure.Persistence.Seeding;

public sealed class SeedOptions
{
    public const string Section = "Seed";

    /// <summary>Aplica as migrations pendentes ao iniciar. Desligado em produção, onde são aplicadas à mão (veja o README).</summary>
    public bool MigrateOnStartup { get; set; } = true;

    /// <summary>Cria os restaurantes do site antigo quando o banco está vazio.</summary>
    public bool DemoData { get; set; }

    /// <summary>Autores criados quando o banco ainda não tem nenhuma conta. Depois disso, quem dá permissões é o superadmin.</summary>
    public IList<SeedUser> Users { get; } = [];

    /// <summary>E-mail do autor que vira o único superadmin. Só vale enquanto não existir um.</summary>
    public string SuperAdminEmail { get; set; } = string.Empty;
}

public sealed class SeedUser
{
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public static class DatabaseInitializer
{
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var options = provider.GetRequiredService<IOptions<SeedOptions>>().Value;
        var db = provider.GetRequiredService<AppDbContext>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        if (options.MigrateOnStartup)
            await db.Database.MigrateAsync(cancellationToken);
        else
            await EnsureNoPendingMigrationsAsync(db, cancellationToken);

        var now = provider.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
        await SeedUsersAsync(db, provider.GetRequiredService<IPasswordHasher>(), options, now, logger, cancellationToken);

        await SetSuperAdminAsync(db, options.SuperAdminEmail, logger, cancellationToken);

        if (options.DemoData)
            await SeedDemoRestaurantsAsync(db, now, logger, cancellationToken);
    }

    private static async Task EnsureNoPendingMigrationsAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count > 0)
            throw new InvalidOperationException($"Aplique as migrations antes de publicar (veja o README): {string.Join(", ", pending)}.");
    }

    private static async Task SeedUsersAsync(
        AppDbContext db, IPasswordHasher hasher, SeedOptions options, DateTime now, ILogger logger, CancellationToken cancellationToken)
    {
        // Só no banco vazio: senão, um autor que trocou de e-mail seria recriado com o antigo e a senha inicial.
        if (await db.Users.AnyAsync(cancellationToken)) return;

        foreach (var seed in options.Users.Where(u => !string.IsNullOrWhiteSpace(u.Email) && !string.IsNullOrWhiteSpace(u.Password)))
        {
            var email = Email.Create(seed.Email);
            db.Users.Add(User.RegisterAuthor(email, seed.DisplayName, hasher.Hash(seed.Password), now));
            logger.AuthorRegistered(email.Value);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SetSuperAdminAsync(AppDbContext db, string configuredEmail, ILogger logger, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(configuredEmail)) return;
        if (await db.Users.AnyAsync(u => u.Role == UserRole.SuperAdmin, cancellationToken)) return;

        var email = Email.Create(configuredEmail);
        var chosen = await db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (chosen is not { Role: UserRole.Admin, IsBlocked: false })
        {
            logger.SuperAdminNotEligible();
            return;
        }

        chosen.PromoteToSuperAdmin();
        await db.SaveChangesAsync(cancellationToken);
        logger.SuperAdminChanged();
    }

    private static async Task SeedDemoRestaurantsAsync(AppDbContext db, DateTime now, ILogger logger, CancellationToken cancellationToken)
    {
        if (await db.Restaurants.AnyAsync(cancellationToken)) return;

        var firstAuthor = await db.Users.OrderBy(u => u.CreatedAt).Select(u => (UserId?)u.Id).FirstOrDefaultAsync(cancellationToken);
        var today = DateOnly.FromDateTime(now);

        Restaurant Demo(string name, string slug, string summary, string cuisine, decimal rating, int daysAgo)
        {
            var details = new RestaurantDetails(name, summary, cuisine, "Uberaba", PriceLevel: PriceLevel.Moderate,
                CoverImageUrl: $"/seed/{slug}.jpg", VisitedOn: today.AddDays(-daysAgo));
            var restaurant = Restaurant.Create(details, Slug.Parse(slug), now);

            if (firstAuthor is { } author)
                restaurant.ReviewBy(author, new ReviewContent(Score.Create(rating)), now);

            return restaurant;
        }

        db.Restaurants.AddRange(
            Demo("Cobbos Café", "cobbos-cafe",
                "Com um ambiente aconchegante, decoração charmosa, uma grande variedade de doces, cafés e bebidas, transforma uma simples pausa para um café em uma experiência especial.",
                "Cafeteria", 4.0m, 30),
            Demo("I Love Smash", "i-love-smash",
                "Com um ambiente moderno e descontraído, decoração jovem, uma grande variedade de hambúrgueres smash e acompanhamentos crocantes, transforma um simples lanche em uma experiência deliciosa e cheia de sabor.",
                "Hamburgueria", 4.5m, 20),
            Demo("Gosto de Festa", "gosto-de-festa",
                "Com um ambiente amplo e tradicional, decoração festiva, uma grande variedade de salgados, tortas, bolos artesanais e doces, transforma uma simples comemoração ou lanche em uma experiência inesquecível.",
                "Confeitaria", 4.5m, 10));

        await db.SaveChangesAsync(cancellationToken);
        logger.DemoDataCreated();
    }
}

internal static partial class SeedLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Autor {Email} cadastrado.")]
    public static partial void AuthorRegistered(this ILogger logger, string email);

    [LoggerMessage(Level = LogLevel.Information, Message = "Superadmin definido pela configuração.")]
    public static partial void SuperAdminChanged(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Seed:SuperAdminEmail não é de um admin com a conta ativa. O site está sem superadmin.")]
    public static partial void SuperAdminNotEligible(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Restaurantes de exemplo criados.")]
    public static partial void DemoDataCreated(this ILogger logger);
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Restaurants;
using NossoSabor.Domain.Common;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Domain.Users;
using NossoSabor.Infrastructure.Persistence;
using NossoSabor.Infrastructure.Persistence.Seeding;
using NossoSabor.Infrastructure.Publishing;
using NossoSabor.Infrastructure.Security;
using NossoSabor.Infrastructure.Storage;

namespace NossoSabor.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        AddPersistence(services, configuration);
        AddSecurity(services, configuration);
        AddStorage(services, configuration);
        AddSitePublishing(services, configuration);
        return services;
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' não configurada.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRestaurantRepository, RestaurantRepository>();
        services.AddScoped<IRestaurantQueries, RestaurantQueries>();

        services.AddOptions<SeedOptions>().Bind(configuration.GetSection(SeedOptions.Section));
    }

    private static void AddSecurity(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.Section))
            .Validate(o => o.Key.Length >= JwtOptions.MinKeyLength, $"Jwt:Key precisa ter pelo menos {JwtOptions.MinKeyLength} caracteres.")
            .ValidateOnStart();

        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
    }

    private static void AddStorage(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(StorageOptions.Section);
        services.AddOptions<StorageOptions>()
            .Bind(section)
            .Validate(o => o.IsValid, "Preencha Storage:Cloudinary (CloudName, ApiKey e ApiSecret) ou use Storage:Provider = Local.")
            .ValidateOnStart();

        if (section.GetValue<StorageProvider>(nameof(StorageOptions.Provider)) == StorageProvider.Cloudinary)
            services.AddHttpClient<IImageStorage, CloudinaryImageStorage>(http => http.Timeout = TimeSpan.FromSeconds(30));
        else
            services.AddSingleton<IImageStorage, LocalImageStorage>();
    }

    private static void AddSitePublishing(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SitePublishingOptions>()
            .Bind(configuration.GetSection(SitePublishingOptions.Section))
            .Validate(o => o.IsValid, "SitePublishing:DeployHookUrl precisa ser um endereço https.")
            .ValidateOnStart();
        services.AddHttpClient<ISitePublisher, VercelSitePublisher>(http => http.Timeout = TimeSpan.FromSeconds(5))
            .RemoveAllLoggers(); // o log padrão mostraria o endereço do Deploy Hook, que é segredo
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Accounts;
using NossoSabor.Application.Restaurants;
using NossoSabor.Domain.Common;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Domain.Users;
using NossoSabor.Infrastructure.Geocoding;
using NossoSabor.Infrastructure.Mailing;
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
        AddGeocoding(services, configuration);
        AddEmail(services, configuration);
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
        services.AddScoped<IEmailLinkRepository, EmailLinkRepository>();
        services.AddScoped<IAccountQueries, AccountQueries>();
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

    private static void AddGeocoding(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GeocodingOptions>()
            .Bind(configuration.GetSection(GeocodingOptions.Section))
            .Validate(o => o.IsValid, "Geocoding:BaseUrl precisa ser um endereço https, com um Geocoding:UserAgent.")
            .ValidateOnStart();

        services.AddSingleton<RequestPacer>();
        services.AddHttpClient<IGeocoder, NominatimGeocoder>((provider, http) =>
        {
            http.Timeout = TimeSpan.FromSeconds(5);
            http.DefaultRequestHeaders.UserAgent.ParseAdd(provider.GetRequiredService<IOptions<GeocodingOptions>>().Value.UserAgent);
        });
    }

    private static void AddEmail(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.Section))
            .Validate(o => o.IsValid, "Com Email:ApiKey, preencha também Email:From (um endereço) e Email:SiteUrl (https).")
            .ValidateOnStart();

        services.AddHttpClient(ResendMailer.HttpClientName, http => http.Timeout = TimeSpan.FromSeconds(10))
            .RemoveAllLoggers(); // o log detalhado mostraria a chave da API
        services.AddSingleton<ResendMailer>();
        services.AddSingleton<IAccountMailer>(provider => provider.GetRequiredService<ResendMailer>());
        services.AddHostedService(provider => provider.GetRequiredService<ResendMailer>());
    }

    private static void AddSitePublishing(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SitePublishingOptions>()
            .Bind(configuration.GetSection(SitePublishingOptions.Section))
            .Validate(o => o.IsValid, "SitePublishing:DeployHookUrl precisa ser um endereço https.")
            .ValidateOnStart();
        services.AddHttpClient(VercelSitePublisher.HttpClientName, http => http.Timeout = TimeSpan.FromSeconds(20))
            .RemoveAllLoggers(); // o log padrão mostraria o endereço do Deploy Hook, que é segredo
        services.AddSingleton<VercelSitePublisher>();
        services.AddSingleton<ISitePublisher>(provider => provider.GetRequiredService<VercelSitePublisher>());
        services.AddHostedService(provider => provider.GetRequiredService<VercelSitePublisher>());
    }
}

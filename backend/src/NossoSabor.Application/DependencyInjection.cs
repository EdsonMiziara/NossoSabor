using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NossoSabor.Application.Accounts;
using NossoSabor.Application.Auth;
using NossoSabor.Application.Images;
using NossoSabor.Application.Restaurants;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<SlugGenerator>();
        services.AddScoped<AuthService>();
        services.AddScoped<EmailLinkIssuer>();
        services.AddScoped<EmailLinkService>();
        services.AddScoped<AccountService>();
        services.AddScoped<ProfileService>();
        services.AddScoped<RestaurantLocator>();
        services.AddScoped<RestaurantService>();
        services.AddScoped<ReviewService>();
        services.AddScoped<ImageService>();

        return services;
    }
}

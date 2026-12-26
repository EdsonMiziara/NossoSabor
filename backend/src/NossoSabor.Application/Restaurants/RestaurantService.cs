using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Auth;
using NossoSabor.Application.Common;
using NossoSabor.Domain.Common;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.Application.Restaurants;

/// <summary>Casos de uso de escrita do cadastro de restaurantes.</summary>
public sealed class RestaurantService(
    IRestaurantRepository restaurants,
    IRestaurantQueries queries,
    SlugGenerator slugGenerator,
    RestaurantLocator locator,
    ICurrentUser currentUser,
    IImageStorage imageStorage,
    ISitePublisher sitePublisher,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<Result<RestaurantDetailDto>> CreateAsync(SaveRestaurantCommand command, CancellationToken cancellationToken = default)
    {
        if (currentUser.Id is not { } userId) return AuthErrors.NotAuthenticated;

        var informedCoordinates = Coordinates.CreateOptional(command.Latitude, command.Longitude);
        var slug = await slugGenerator.GenerateUniqueAsync(command.Name, cancellationToken: cancellationToken);
        var restaurant = Restaurant.Create(ToDetails(command), slug, Now);
        restaurant.MarkAddedBy(userId);
        restaurant.PlaceAt(await locator.LocateAsync(restaurant, informedCoordinates, previous: (null, null), cancellationToken));

        restaurants.Add(restaurant);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await sitePublisher.RequestRebuildAsync();

        return await LoadDetailAsync(restaurant.Id, cancellationToken);
    }

    public async Task<Result<RestaurantDetailDto>> UpdateAsync(Guid id, SaveRestaurantCommand command, CancellationToken cancellationToken = default)
    {
        var restaurant = await restaurants.GetByIdAsync(new RestaurantId(id), cancellationToken);
        if (restaurant is null) return RestaurantErrors.NotFound;

        var informedCoordinates = Coordinates.CreateOptional(command.Latitude, command.Longitude);
        var previousCover = restaurant.CoverImageUrl;
        var previousAddress = (restaurant.Address, restaurant.City);
        if (restaurant.Name != command.Name.Trim())
            restaurant.ChangeSlug(await slugGenerator.GenerateUniqueAsync(command.Name, restaurant.Id, cancellationToken));

        restaurant.UpdateDetails(ToDetails(command), Now);
        if (command.AddedByMe && currentUser.Id is { } userId) restaurant.MarkAddedBy(userId);

        restaurant.PlaceAt(await locator.LocateAsync(restaurant, informedCoordinates, previousAddress, cancellationToken));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Já está salvo: se o autor fechar a página agora, a foto antiga ainda é apagada e o site, refeito.
        if (previousCover is not null && previousCover != restaurant.CoverImageUrl)
            await imageStorage.DeleteAsync(previousCover, CancellationToken.None);
        await sitePublisher.RequestRebuildAsync();

        return await LoadDetailAsync(restaurant.Id, cancellationToken);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var restaurant = await restaurants.GetByIdAsync(new RestaurantId(id), cancellationToken);
        if (restaurant is null) return RestaurantErrors.NotFound;

        restaurants.Remove(restaurant);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (restaurant.CoverImageUrl is not null)
            await imageStorage.DeleteAsync(restaurant.CoverImageUrl, CancellationToken.None);
        await sitePublisher.RequestRebuildAsync();

        return Result.Success();
    }

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private async Task<Result<RestaurantDetailDto>> LoadDetailAsync(RestaurantId id, CancellationToken cancellationToken) =>
        await queries.GetByIdAsync(id.Value, cancellationToken) is { } detail ? detail : RestaurantErrors.NotFound;

    private static RestaurantDetails ToDetails(SaveRestaurantCommand c) => new(
        c.Name, c.Summary, c.Cuisine, c.City, c.Address, (PriceLevel?)c.PriceLevel,
        c.CoverImageUrl, c.InstagramUrl, c.MapsUrl, c.VisitedOn, c.VisitType);
}

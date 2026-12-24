using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Common;
using NossoSabor.Domain.Common;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.Application.Restaurants;

/// <summary>Casos de uso de escrita do cadastro de restaurantes.</summary>
public sealed class RestaurantService(
    IRestaurantRepository restaurants,
    IRestaurantQueries queries,
    SlugGenerator slugGenerator,
    IImageStorage imageStorage,
    ISitePublisher sitePublisher,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<Result<RestaurantDetailDto>> CreateAsync(SaveRestaurantCommand command, CancellationToken cancellationToken = default)
    {
        var slug = await slugGenerator.GenerateUniqueAsync(command.Name, cancellationToken: cancellationToken);
        var restaurant = Restaurant.Create(ToDetails(command), slug, Now);

        restaurants.Add(restaurant);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await sitePublisher.RequestRebuildAsync();

        return await LoadDetailAsync(restaurant.Id, cancellationToken);
    }

    public async Task<Result<RestaurantDetailDto>> UpdateAsync(Guid id, SaveRestaurantCommand command, CancellationToken cancellationToken = default)
    {
        var restaurant = await restaurants.GetByIdAsync(new RestaurantId(id), cancellationToken);
        if (restaurant is null) return RestaurantErrors.NotFound;

        var previousCover = restaurant.CoverImageUrl;
        if (restaurant.Name != command.Name.Trim())
            restaurant.ChangeSlug(await slugGenerator.GenerateUniqueAsync(command.Name, restaurant.Id, cancellationToken));

        restaurant.UpdateDetails(ToDetails(command), Now);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (previousCover is not null && previousCover != restaurant.CoverImageUrl)
            await imageStorage.DeleteAsync(previousCover, cancellationToken);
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
            await imageStorage.DeleteAsync(restaurant.CoverImageUrl, cancellationToken);
        await sitePublisher.RequestRebuildAsync();

        return Result.Success();
    }

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private async Task<Result<RestaurantDetailDto>> LoadDetailAsync(RestaurantId id, CancellationToken cancellationToken) =>
        await queries.GetByIdAsync(id.Value, cancellationToken) is { } detail ? detail : RestaurantErrors.NotFound;

    private static RestaurantDetails ToDetails(SaveRestaurantCommand c) => new(
        c.Name, c.Summary, c.Cuisine, c.City, c.Address, (PriceLevel?)c.PriceLevel,
        c.CoverImageUrl, c.InstagramUrl, c.MapsUrl, c.VisitedOn);
}

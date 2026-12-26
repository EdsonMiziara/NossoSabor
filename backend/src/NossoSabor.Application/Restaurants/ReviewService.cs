using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Auth;
using NossoSabor.Application.Common;
using NossoSabor.Domain.Common;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.Application.Restaurants;

/// <summary>Casos de uso da avaliação do autor logado e da avaliação conjunta.</summary>
public sealed class ReviewService(
    IRestaurantRepository restaurants,
    IRestaurantQueries queries,
    ICurrentUser currentUser,
    ISitePublisher sitePublisher,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<Result<RestaurantDetailDto>> SaveMyReviewAsync(Guid restaurantId, SaveReviewCommand command, CancellationToken cancellationToken = default)
    {
        if (currentUser.Id is not { } authorId) return AuthErrors.NotAuthenticated;

        var restaurant = await restaurants.GetByIdAsync(new RestaurantId(restaurantId), cancellationToken);
        if (restaurant is null) return RestaurantErrors.NotFound;

        restaurant.ReviewBy(authorId, ToContent(command), clock.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await sitePublisher.RequestRebuildAsync();

        return await queries.GetByIdAsync(restaurantId, cancellationToken) is { } detail ? detail : RestaurantErrors.NotFound;
    }

    public async Task<Result> DeleteMyReviewAsync(Guid restaurantId, CancellationToken cancellationToken = default)
    {
        if (currentUser.Id is not { } authorId) return AuthErrors.NotAuthenticated;

        var restaurant = await restaurants.GetByIdAsync(new RestaurantId(restaurantId), cancellationToken);
        if (restaurant is null) return RestaurantErrors.NotFound;
        if (restaurant.FindReviewBy(authorId) is null) return RestaurantErrors.ReviewNotFound;

        restaurant.RemoveReviewBy(authorId, clock.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await sitePublisher.RequestRebuildAsync();

        return Result.Success();
    }

    /// <summary>Qualquer um dos autores escreve pelos dois.</summary>
    public async Task<Result<RestaurantDetailDto>> SaveJointReviewAsync(Guid restaurantId, SaveJointReviewCommand command, CancellationToken cancellationToken = default)
    {
        var restaurant = await restaurants.GetByIdAsync(new RestaurantId(restaurantId), cancellationToken);
        if (restaurant is null) return RestaurantErrors.NotFound;

        restaurant.WriteJointReview(command.Text, clock.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await sitePublisher.RequestRebuildAsync();

        return await queries.GetByIdAsync(restaurantId, cancellationToken) is { } detail ? detail : RestaurantErrors.NotFound;
    }

    private static ReviewContent ToContent(SaveReviewCommand c) => new(
        Score.Create(c.Rating),
        Score.CreateOptional(c.Food),
        Score.CreateOptional(c.Service),
        Score.CreateOptional(c.Ambience),
        Score.CreateOptional(c.Value),
        c.Comment,
        c.HighlightDish);
}

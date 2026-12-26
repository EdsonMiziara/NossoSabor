using Microsoft.EntityFrameworkCore;
using NossoSabor.Application.Restaurants;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.Infrastructure.Persistence;

/// <summary>Lado de leitura: consultas sem rastreamento, projetadas direto para DTOs.</summary>
internal sealed class RestaurantQueries(AppDbContext db) : IRestaurantQueries
{
    public async Task<PagedResult<RestaurantSummaryDto>> ListAsync(RestaurantListQuery query, CancellationToken cancellationToken = default)
    {
        var restaurants = Filter(db.Restaurants.AsNoTracking(), query);

        restaurants = query.Sort switch
        {
            RestaurantSort.Rating => restaurants
                .OrderByDescending(r => r.Reviews.Average(x => (decimal?)x.Rating.Value))
                .ThenBy(r => r.Name),
            RestaurantSort.Name => restaurants.OrderBy(r => r.Name),
            _ => restaurants.OrderByDescending(r => r.VisitedOn).ThenByDescending(r => r.CreatedAt),
        };

        var total = await restaurants.CountAsync(cancellationToken);
        var rows = await restaurants
            .Skip((query.SafePage - 1) * query.SafePageSize)
            .Take(query.SafePageSize)
            .Select(r => new
            {
                r.Id,
                r.Slug,
                r.Name,
                r.Summary,
                r.Cuisine,
                r.City,
                r.PriceLevel,
                r.CoverImageUrl,
                r.VisitedOn,
                Average = r.Reviews.Average(x => (decimal?)x.Rating.Value),
                Count = r.Reviews.Count,
                r.Coordinates,
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new RestaurantSummaryDto(
                r.Id.Value, r.Slug.Value, r.Name, r.Summary, r.Cuisine, r.City, (int?)r.PriceLevel,
                r.CoverImageUrl, r.VisitedOn, Round(r.Average), r.Count,
                r.Coordinates?.Latitude, r.Coordinates?.Longitude))
            .ToList();

        return new PagedResult<RestaurantSummaryDto>(items, total, query.SafePage, query.SafePageSize);
    }

    public async Task<RestaurantDetailDto?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        Slug.TryParse(slug, out var parsed)
            ? await GetDetailAsync(r => r.Slug == parsed!, cancellationToken)
            : null;

    public Task<RestaurantDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var restaurantId = new RestaurantId(id);
        return GetDetailAsync(r => r.Id == restaurantId, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetCuisinesAsync(CancellationToken cancellationToken = default) =>
        await db.Restaurants.AsNoTracking()
            .Where(r => r.Cuisine != null)
            .Select(r => r.Cuisine!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync(cancellationToken);

    public async Task<StatsDto> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var restaurantCount = await db.Restaurants.CountAsync(cancellationToken);
        var reviewCount = await db.Reviews.CountAsync(cancellationToken);

        // Média das médias de cada restaurante, para que todos pesem igual.
        var averages = await db.Reviews
            .GroupBy(r => r.RestaurantId)
            .Select(g => g.Average(x => x.Rating.Value))
            .ToListAsync(cancellationToken);

        var favoriteCuisine = await db.Restaurants
            .Where(r => r.Cuisine != null)
            .GroupBy(r => r.Cuisine)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefaultAsync(cancellationToken);

        var cities = await db.Restaurants
            .Where(r => r.City != null)
            .Select(r => r.City!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync(cancellationToken);

        return new StatsDto(
            restaurantCount,
            ReviewedCount: averages.Count,
            reviewCount,
            averages.Count == 0 ? null : Round(averages.Average()),
            favoriteCuisine,
            cities);
    }

    private static IQueryable<Restaurant> Filter(IQueryable<Restaurant> restaurants, RestaurantListQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            restaurants = restaurants.Where(r =>
                r.Name.Contains(term) || r.Summary.Contains(term) || (r.Cuisine != null && r.Cuisine.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(query.Cuisine))
            restaurants = restaurants.Where(r => r.Cuisine == query.Cuisine);

        if (!string.IsNullOrWhiteSpace(query.City))
            restaurants = restaurants.Where(r => r.City == query.City);

        return restaurants;
    }

    private async Task<RestaurantDetailDto?> GetDetailAsync(
        System.Linq.Expressions.Expression<Func<Restaurant, bool>> predicate, CancellationToken cancellationToken)
    {
        var restaurant = await db.Restaurants.AsNoTracking()
            .Include(r => r.Reviews)
            .FirstOrDefaultAsync(predicate, cancellationToken);
        if (restaurant is null) return null;

        var userIds = restaurant.Reviews.Select(r => r.AuthorId).ToHashSet();
        if (restaurant.AddedById is { } addedById) userIds.Add(addedById);
        var users = await db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var reviews = restaurant.Reviews
            .OrderBy(r => r.CreatedAt)
            .Select(r => new ReviewDto(
                r.Id.Value, r.AuthorId.Value, users[r.AuthorId].DisplayName, users[r.AuthorId].AvatarUrl, users[r.AuthorId].Title,
                r.Rating.Value, r.Food?.Value, r.Service?.Value, r.Ambience?.Value, r.Value?.Value,
                r.Comment, r.HighlightDish, r.CreatedAt, r.UpdatedAt))
            .ToList();

        return new RestaurantDetailDto(
            restaurant.Id.Value, restaurant.Slug.Value, restaurant.Name, restaurant.Summary, restaurant.Cuisine,
            restaurant.City, restaurant.Address, (int?)restaurant.PriceLevel, restaurant.CoverImageUrl,
            restaurant.InstagramUrl, restaurant.MapsUrl, restaurant.VisitedOn, restaurant.VisitType,
            restaurant.AddedById is { } id ? users[id].DisplayName : null,
            restaurant.Coordinates?.Latitude, restaurant.Coordinates?.Longitude, restaurant.AverageRating,
            restaurant.JointReview, reviews,
            restaurant.CreatedAt, restaurant.UpdatedAt);
    }

    private static decimal? Round(decimal? value) => value is { } v ? Score.RoundAverage(v) : null;
}

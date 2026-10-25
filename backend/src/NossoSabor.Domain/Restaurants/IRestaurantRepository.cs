namespace NossoSabor.Domain.Restaurants;

public interface IRestaurantRepository
{
    /// <summary>Carrega o agregado completo (com as avaliações).</summary>
    Task<Restaurant?> GetByIdAsync(RestaurantId id, CancellationToken cancellationToken = default);

    Task<bool> SlugExistsAsync(Slug slug, RestaurantId? ignoring = null, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);

    void Add(Restaurant restaurant);

    void Remove(Restaurant restaurant);
}

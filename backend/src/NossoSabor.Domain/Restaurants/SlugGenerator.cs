namespace NossoSabor.Domain.Restaurants;

/// <summary>
/// Serviço de domínio: a unicidade do slug depende de outros restaurantes,
/// então não cabe dentro de um único agregado.
/// </summary>
public sealed class SlugGenerator(IRestaurantRepository restaurants)
{
    public async Task<Slug> GenerateUniqueAsync(string name, RestaurantId? ignoring = null, CancellationToken cancellationToken = default)
    {
        var baseSlug = Slug.FromText(name);
        var slug = baseSlug;

        for (var suffix = 2; await restaurants.SlugExistsAsync(slug, ignoring, cancellationToken); suffix++)
            slug = baseSlug.WithSuffix(suffix);

        return slug;
    }
}

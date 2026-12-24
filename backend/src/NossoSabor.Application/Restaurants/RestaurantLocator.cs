using NossoSabor.Application.Abstractions;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.Application.Restaurants;

/// <summary>Decide onde o restaurante aparece no mapa.</summary>
public sealed class RestaurantLocator(IGeocoder geocoder)
{
    /// <param name="restaurant">Restaurante já com o endereço novo e ainda com as coordenadas antigas.</param>
    /// <param name="informed">Coordenadas vindas do formulário, que podem ser só as antigas de volta.</param>
    /// <param name="addressChanged">Se o endereço ou a cidade mudaram nesta gravação.</param>
    /// <param name="cancellationToken">Cancela a busca.</param>
    public async Task<Coordinates?> LocateAsync(
        Restaurant restaurant, Coordinates? informed, bool addressChanged, CancellationToken cancellationToken = default)
    {
        var adjustedByHand = informed is not null && informed != restaurant.Coordinates;
        if (adjustedByHand) return informed;

        if (!addressChanged && restaurant.Coordinates is not null) return restaurant.Coordinates;

        return restaurant.Address is { } address
            ? await geocoder.FindAsync(address, restaurant.City, cancellationToken)
            : null;
    }
}

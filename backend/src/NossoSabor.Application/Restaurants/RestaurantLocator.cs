using NossoSabor.Application.Abstractions;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.Application.Restaurants;

/// <summary>Decide onde o restaurante aparece no mapa.</summary>
public sealed class RestaurantLocator(IGeocoder geocoder)
{
    /// <param name="restaurant">Restaurante já com o endereço novo e ainda com as coordenadas antigas.</param>
    /// <param name="informed">Coordenadas vindas do formulário, que podem ser só as antigas de volta.</param>
    /// <param name="previous">Endereço e cidade antes desta gravação.</param>
    /// <param name="cancellationToken">Cancela a busca.</param>
    public async Task<Coordinates?> LocateAsync(
        Restaurant restaurant, Coordinates? informed, (string? Address, string? City) previous,
        CancellationToken cancellationToken = default)
    {
        var adjustedByHand = informed is not null && informed != restaurant.Coordinates;
        if (adjustedByHand) return informed;

        // Tirar o endereço tira do mapa; quem nunca teve endereço fica com as coordenadas digitadas à mão.
        if (restaurant.Address is not { } address)
            return previous.Address is null ? restaurant.Coordinates : null;

        var addressChanged = previous != (address, restaurant.City);
        if (!addressChanged && restaurant.Coordinates is not null) return restaurant.Coordinates;

        // Com a busca desligada ou sem resultado, as coordenadas atuais não podem sumir em silêncio.
        return await geocoder.FindAsync(address, restaurant.City, cancellationToken) ?? restaurant.Coordinates;
    }
}

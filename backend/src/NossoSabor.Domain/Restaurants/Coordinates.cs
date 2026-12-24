using NossoSabor.Domain.Common;

namespace NossoSabor.Domain.Restaurants;

/// <summary>Ponto no mapa, em graus, com 6 casas decimais (cerca de 10 cm).</summary>
public sealed record Coordinates
{
    public const int DecimalPlaces = 6;

    private Coordinates(decimal latitude, decimal longitude)
    {
        Latitude = latitude;
        Longitude = longitude;
    }

    public decimal Latitude { get; }
    public decimal Longitude { get; }

    public static Coordinates Create(decimal latitude, decimal longitude)
    {
        if (latitude is < -90 or > 90 || longitude is < -180 or > 180)
            throw new DomainException("coordinates.invalid", "A latitude vai de -90 a 90 e a longitude, de -180 a 180.");

        return new Coordinates(Math.Round(latitude, DecimalPlaces), Math.Round(longitude, DecimalPlaces));
    }

    /// <summary>Os dois valores vêm juntos ou nenhum vem.</summary>
    public static Coordinates? CreateOptional(decimal? latitude, decimal? longitude) => (latitude, longitude) switch
    {
        (null, null) => null,
        ({ } lat, { } lon) => Create(lat, lon),
        _ => throw new DomainException("coordinates.incomplete", "Informe a latitude e a longitude juntas."),
    };
}

using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NossoSabor.Application.Abstractions;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.Infrastructure.Geocoding;

public sealed class GeocodingOptions
{
    public const string Section = "Geocoding";

    /// <summary>
    /// Servidor do Nominatim, ex.: https://nominatim.openstreetmap.org. Vazio desliga a busca.
    /// Antes de ligar, leia as regras de uso: https://operations.osmfoundation.org/policies/nominatim/
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Identifica o aplicativo, como as regras de uso exigem.</summary>
    public string UserAgent { get; set; } = "NossoSabor/1.0";

    public bool IsValid => BaseUrl.Length == 0
        || (Uri.TryCreate(BaseUrl, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps && UserAgent.Length > 0);
}

/// <summary>Busca coordenadas no Nominatim (OpenStreetMap): https://nominatim.org/release-docs/latest/api/Search/</summary>
internal sealed class NominatimGeocoder(
    HttpClient http, RequestPacer pacer, IOptions<GeocodingOptions> options, ILogger<NominatimGeocoder> logger) : IGeocoder
{
    public async Task<Coordinates?> FindAsync(string address, string? city, CancellationToken cancellationToken = default)
    {
        var baseUrl = options.Value.BaseUrl.TrimEnd('/');
        if (baseUrl.Length == 0) return null;

        var query = Uri.EscapeDataString(city is null ? address : $"{address}, {city}");
        var url = new Uri($"{baseUrl}/search?format=jsonv2&limit=1&countrycodes=br&q={query}");

        try
        {
            await pacer.WaitForTurnAsync(cancellationToken);
            var places = await http.GetFromJsonAsync<IReadOnlyList<Place>>(url, cancellationToken);
            return places is [var place, ..] ? place.ToCoordinates() : null;
        }
        catch (Exception ex) when (IsServiceFailure(ex, cancellationToken))
        {
            logger.GeocodingFailed(ex);
            return null;
        }
    }

    private static bool IsServiceFailure(Exception ex, CancellationToken cancellationToken) =>
        ex is HttpRequestException or JsonException or FormatException
        || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested); // tempo esgotado

    /// <summary>O Nominatim devolve os números como texto.</summary>
    private sealed record Place(string Lat, string Lon)
    {
        public Coordinates ToCoordinates() => Coordinates.Create(
            decimal.Parse(Lat, CultureInfo.InvariantCulture), decimal.Parse(Lon, CultureInfo.InvariantCulture));
    }
}

internal static partial class GeocodingLog
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Falha ao buscar as coordenadas do endereço. O restaurante foi salvo sem elas.")]
    public static partial void GeocodingFailed(this ILogger logger, Exception exception);
}

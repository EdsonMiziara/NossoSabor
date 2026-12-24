using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using NossoSabor.Application.Restaurants;

namespace NossoSabor.IntegrationTests;

/// <summary>As coordenadas dos restaurantes. O Nominatim é simulado.</summary>
public sealed class GeocodingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Found = """[{"lat":"-19.7472345","lon":"-47.9381","display_name":"Rua A"}]""";
    private static readonly (string, string) Enabled = ("Geocoding:BaseUrl", "https://nominatim.exemplo.com");

    [Fact]
    public async Task Create_ComEndereco_DevolveAsCoordenadasNoDetalheENaLista()
    {
        var nominatim = new ExternalServiceStub(HttpStatusCode.OK, Found);
        var author = await factory.CreateAuthorClientAsync(nominatim, Enabled);

        var created = await author.CreateRestaurantAsync(TestData.Restaurant("No Mapa") with { Address = "Rua São João, 10" });

        Assert.Equal((-19.747234m, -47.9381m), (created.Latitude, created.Longitude));
        var list = await author.GetFromJsonAsync<PagedResult<RestaurantSummaryDto>>("/api/restaurants?search=No Mapa");
        var listed = Assert.Single(list!.Items);
        Assert.Equal((created.Latitude, created.Longitude), (listed.Latitude, listed.Longitude));

        var request = Assert.Single(nominatim.Requests);
        Assert.Contains("q=Rua%20S%C3%A3o%20Jo%C3%A3o%2C%2010%2C%20Uberaba", request.Url.AbsoluteUri, StringComparison.Ordinal);
        Assert.StartsWith("NossoSabor/", request.UserAgent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "[]")]
    [InlineData(HttpStatusCode.OK, "<html>manutenção</html>")]
    [InlineData(HttpStatusCode.TooManyRequests, "")]
    public async Task Create_SemRespostaUtil_SalvaSemCoordenadas(HttpStatusCode status, string body)
    {
        var author = await factory.CreateAuthorClientAsync(new ExternalServiceStub(status, body), Enabled);

        var created = await author.CreateRestaurantAsync(TestData.Restaurant("Fora do Mapa") with { Address = "Rua B" });

        Assert.Null(created.Latitude);
        Assert.Null(created.Longitude);
    }

    [Fact]
    public async Task Create_ComBuscaDesligada_NaoConsulta()
    {
        var nominatim = new ExternalServiceStub(HttpStatusCode.OK, Found);
        var author = await factory.CreateAuthorClientAsync(nominatim);

        await author.CreateRestaurantAsync(TestData.Restaurant("Busca Desligada") with { Address = "Rua C" });

        Assert.Empty(nominatim.Requests);
    }

    [Theory]
    [InlineData(91, 0, "coordinates.invalid")]
    [InlineData(10, null, "coordinates.incomplete")]
    public async Task Create_ComCoordenadasInvalidas_Devolve400(int latitude, int? longitude, string code)
    {
        var author = await factory.CreateAuthorClientAsync();

        var response = await author.PostAsJsonAsync("/api/restaurants",
            TestData.Restaurant("Inválido") with { Latitude = latitude, Longitude = longitude });

        await response.AssertProblemAsync(HttpStatusCode.BadRequest, code);
    }

    [Fact]
    public async Task GravacoesAoMesmoTempo_ConsultamNoMaximoUmaVezPorSegundo()
    {
        var times = new ConcurrentQueue<long>();
        var nominatim = new ExternalServiceStub(_ =>
        {
            times.Enqueue(Stopwatch.GetTimestamp());
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Found) };
        });
        var author = await factory.CreateAuthorClientAsync(nominatim, Enabled);

        await Task.WhenAll(Enumerable.Range(1, 3).Select(i =>
            author.CreateRestaurantAsync(TestData.Restaurant($"Simultâneo {i}") with { Address = $"Rua {i}" })));

        var sorted = times.Order().ToList();
        Assert.Equal(3, sorted.Count);
        Assert.All(sorted.Zip(sorted.Skip(1)), pair =>
            Assert.True(Stopwatch.GetElapsedTime(pair.First, pair.Second) >= TimeSpan.FromSeconds(1)));
    }
}

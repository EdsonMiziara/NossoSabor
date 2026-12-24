using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace NossoSabor.IntegrationTests;

public sealed class RestaurantsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient(
        new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    [Fact]
    public async Task List_BancoComDadosDeExemplo_DevolveOsRestaurantes()
    {
        var page = await _client.GetFromJsonAsync<RestaurantPage>("/api/restaurants");

        Assert.NotNull(page);
        Assert.Contains(page.Items, r => r.Slug == "cobbos-cafe");
    }

    [Fact]
    public async Task GetBySlug_RestauranteInexistente_Devolve404()
    {
        var response = await _client.GetAsync("/api/restaurants/nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_SemLogin_Devolve401()
    {
        var response = await _client.PostAsJsonAsync("/api/restaurants", new { name = "Teste", summary = "Teste" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed record RestaurantPage(IReadOnlyList<RestaurantItem> Items);

    private sealed record RestaurantItem(string Slug);
}

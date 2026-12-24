using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using NossoSabor.Api.Controllers;
using NossoSabor.Application.Auth;
using NossoSabor.Application.Restaurants;

namespace NossoSabor.IntegrationTests;

/// <summary>O que os autores fazem no painel, do login à exclusão, com a API e o banco de verdade.</summary>
public sealed class AuthorFlowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0];

    [Fact]
    public async Task Login_ComSenhaErrada_Devolve401()
    {
        var response = await factory.CreateVisitorClient()
            .PostAsJsonAsync("/api/auth/login", new LoginCommand(ApiFactory.AuthorEmail, "senha-errada"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ComSenhaCorreta_IdentificaOAutor()
    {
        var author = await factory.CreateAuthorClientAsync();

        var me = await author.GetFromJsonAsync<UserDto>("/api/auth/me");

        Assert.Equal(ApiFactory.AuthorName, me?.DisplayName);
    }

    [Fact]
    public async Task Create_ComDadosValidos_FicaVisivelParaVisitantes()
    {
        var author = await factory.CreateAuthorClientAsync();

        var response = await author.PostAsJsonAsync("/api/restaurants", Command("Pão & Prosa"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var found = await factory.CreateVisitorClient().GetFromJsonAsync<RestaurantDetailDto>(response.Headers.Location);
        Assert.Equal("Pão & Prosa", found?.Name);
        Assert.Equal("pao-prosa", found?.Slug);
    }

    [Fact]
    public async Task Create_SemNome_Devolve400ComOCodigoDoErro()
    {
        var author = await factory.CreateAuthorClientAsync();

        var response = await author.PostAsJsonAsync("/api/restaurants", Command(" "));

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "slug.empty");
    }

    [Fact]
    public async Task Update_TrocandoONome_TrocaOEndereco()
    {
        var author = await factory.CreateAuthorClientAsync();
        var created = await CreateRestaurantAsync(author, Command("Nome Antigo"));

        var response = await author.PutAsJsonAsync($"/api/restaurants/{created.Id}", Command("Nome Novo") with { City = "Araxá" });

        response.EnsureSuccessStatusCode();
        var updated = await author.GetFromJsonAsync<RestaurantDetailDto>("/api/restaurants/nome-novo");
        Assert.Equal((created.Id, "Araxá"), (updated!.Id, updated.City));
        Assert.Equal(HttpStatusCode.NotFound, (await author.GetAsync("/api/restaurants/nome-antigo")).StatusCode);
    }

    [Fact]
    public async Task Review_SalvaDuasVezes_AtualizaAMesmaAvaliacao()
    {
        var author = await factory.CreateAuthorClientAsync();
        var created = await CreateRestaurantAsync(author, Command("Avaliado Duas Vezes"));
        var url = $"/api/restaurants/{created.Id}/reviews/me";

        (await author.PutAsJsonAsync(url, new SaveReviewCommand(3, 3, null, null, null, "Razoável", null))).EnsureSuccessStatusCode();
        (await author.PutAsJsonAsync(url, new SaveReviewCommand(4.5m, null, 5, null, null, "Melhorou", "Pudim"))).EnsureSuccessStatusCode();

        var detail = await author.GetFromJsonAsync<RestaurantDetailDto>($"/api/restaurants/{created.Slug}");
        var review = Assert.Single(detail!.Reviews);
        Assert.Equal((4.5m, null, 5m, "Melhorou"), (review.Rating, review.Food, review.Service, review.Comment));
        Assert.Equal(ApiFactory.AuthorName, review.AuthorName);
        Assert.Equal(4.5m, detail.AverageRating);
    }

    [Fact]
    public async Task Review_Excluida_DeixaORestauranteSemNota()
    {
        var author = await factory.CreateAuthorClientAsync();
        var created = await CreateRestaurantAsync(author, Command("Sem Avaliação"));
        var url = $"/api/restaurants/{created.Id}/reviews/me";
        (await author.PutAsJsonAsync(url, new SaveReviewCommand(4, null, null, null, null, null, null))).EnsureSuccessStatusCode();

        var response = await author.DeleteAsync(url);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var detail = await author.GetFromJsonAsync<RestaurantDetailDto>($"/api/restaurants/{created.Slug}");
        Assert.Empty(detail!.Reviews);
        Assert.Null(detail.AverageRating);
    }

    [Fact]
    public async Task Delete_RestauranteComAvaliacao_RemoveTudo()
    {
        var author = await factory.CreateAuthorClientAsync();
        var created = await CreateRestaurantAsync(author, Command("Vai Sumir"));
        var review = new SaveReviewCommand(4, null, null, null, null, null, null);
        (await author.PutAsJsonAsync($"/api/restaurants/{created.Id}/reviews/me", review)).EnsureSuccessStatusCode();

        var response = await author.DeleteAsync($"/api/restaurants/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await author.GetAsync($"/api/restaurants/{created.Slug}")).StatusCode);
    }

    [Fact]
    public async Task Upload_ArquivoQueNaoEImagem_Devolve400()
    {
        var author = await factory.CreateAuthorClientAsync();

        var response = await UploadAsync(author, "<script>alert(1)</script>"u8.ToArray());

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "image.unsupported");
    }

    [Fact]
    public async Task Upload_SemLogin_Devolve401()
    {
        var response = await UploadAsync(factory.CreateVisitorClient(), Jpeg);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Capa_TrocadaOuComRestauranteExcluido_ApagaAFotoAntiga()
    {
        var author = await factory.CreateAuthorClientAsync();
        var firstCover = await UploadCoverAsync(author);
        var secondCover = await UploadCoverAsync(author);
        var created = await CreateRestaurantAsync(author, Command("Com Foto") with { CoverImageUrl = firstCover });

        await author.PutAsJsonAsync($"/api/restaurants/{created.Id}", Command("Com Foto") with { CoverImageUrl = secondCover });
        Assert.False(File.Exists(PathOf(firstCover)));
        Assert.True(File.Exists(PathOf(secondCover)));

        await author.DeleteAsync($"/api/restaurants/{created.Id}");
        Assert.False(File.Exists(PathOf(secondCover)));
    }

    private static SaveRestaurantCommand Command(string name) =>
        new(name, "Resumo de teste", "Cafeteria", "Uberaba", null, 2, null, null, null, null);

    private static async Task<RestaurantDetailDto> CreateRestaurantAsync(HttpClient author, SaveRestaurantCommand command)
    {
        var response = await author.PostAsJsonAsync("/api/restaurants", command);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RestaurantDetailDto>())!;
    }

    private static async Task<string> UploadCoverAsync(HttpClient author)
    {
        var response = await UploadAsync(author, Jpeg);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UploadResponse>())!.Url;
    }

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, byte[] bytes)
    {
        using var form = new MultipartFormDataContent { { new ByteArrayContent(bytes), "file", "foto.jpg" } };
        return await client.PostAsync("/api/uploads/images", form);
    }

    private string PathOf(string url) => Path.Combine(factory.UploadsPath, url["/uploads/".Length..]);

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(code, problem?.Extensions["code"]?.ToString());
    }
}

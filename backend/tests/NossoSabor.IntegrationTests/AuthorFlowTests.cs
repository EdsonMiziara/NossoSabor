using System.Net;
using System.Net.Http.Json;
using NossoSabor.Api.Controllers;
using NossoSabor.Application.Auth;
using NossoSabor.Application.Restaurants;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.IntegrationTests;

/// <summary>O que os autores fazem no painel, do login à exclusão, com a API e o banco de verdade.</summary>
public sealed class AuthorFlowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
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

        var me = await author.GetFromJsonAsync<UserDto>("/api/auth/me", TestData.Json);

        Assert.Equal(ApiFactory.AuthorName, me?.DisplayName);
    }

    [Fact]
    public async Task Create_ComDadosValidos_FicaVisivelParaVisitantes()
    {
        var author = await factory.CreateAuthorClientAsync();

        var response = await author.PostAsJsonAsync("/api/restaurants", TestData.Restaurant("Pão & Prosa"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var found = await factory.CreateVisitorClient().GetFromJsonAsync<RestaurantDetailDto>(response.Headers.Location);
        Assert.Equal("Pão & Prosa", found?.Name);
        Assert.Equal("pao-prosa", found?.Slug);
    }

    [Fact]
    public async Task Create_SemNome_Devolve400ComOCodigoDoErro()
    {
        var author = await factory.CreateAuthorClientAsync();

        var response = await author.PostAsJsonAsync("/api/restaurants", TestData.Restaurant(" "));

        await response.AssertProblemAsync(HttpStatusCode.BadRequest, "slug.empty");
    }

    [Fact]
    public async Task Update_TrocandoONome_TrocaOEndereco()
    {
        var author = await factory.CreateAuthorClientAsync();
        var created = await author.CreateRestaurantAsync(TestData.Restaurant("Nome Antigo"));

        var response = await author.PutAsJsonAsync($"/api/restaurants/{created.Id}", TestData.Restaurant("Nome Novo") with { City = "Araxá" });

        response.EnsureSuccessStatusCode();
        var updated = await author.GetFromJsonAsync<RestaurantDetailDto>("/api/restaurants/nome-novo");
        Assert.Equal((created.Id, "Araxá"), (updated!.Id, updated.City));
        Assert.Equal(HttpStatusCode.NotFound, (await author.GetAsync("/api/restaurants/nome-antigo")).StatusCode);
    }

    [Fact]
    public async Task Review_SalvaDuasVezes_AtualizaAMesmaAvaliacao()
    {
        var author = await factory.CreateAuthorClientAsync();
        var created = await author.CreateRestaurantAsync(TestData.Restaurant("Avaliado Duas Vezes"));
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
        var created = await author.CreateRestaurantAsync(TestData.Restaurant("Sem Avaliação"));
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
        var created = await author.CreateRestaurantAsync(TestData.Restaurant("Vai Sumir"));
        var review = new SaveReviewCommand(4, null, null, null, null, null, null);
        (await author.PutAsJsonAsync($"/api/restaurants/{created.Id}/reviews/me", review)).EnsureSuccessStatusCode();

        var response = await author.DeleteAsync($"/api/restaurants/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await author.GetAsync($"/api/restaurants/{created.Slug}")).StatusCode);
    }

    [Fact]
    public async Task Create_ComDelivery_MostraOTipoEQuemAdicionou()
    {
        var author = await factory.CreateAuthorClientAsync();

        var created = await author.CreateRestaurantAsync(TestData.Restaurant("Só Delivery") with { VisitType = VisitType.Delivery });

        var json = await factory.CreateVisitorClient().GetStringAsync($"/api/restaurants/{created.Slug}");
        Assert.Contains("\"visitType\":\"delivery\"", json, StringComparison.Ordinal);
        Assert.Contains($"\"addedByName\":\"{ApiFactory.AuthorName}\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task JointReview_PublicadaERemovida_ApareceSoEnquantoExiste()
    {
        var author = await factory.CreateAuthorClientAsync();
        var created = await author.CreateRestaurantAsync(TestData.Restaurant("Avaliado Juntos"));
        var url = $"/api/restaurants/{created.Id}/reviews/joint";
        async Task<string?> ReadAsync() =>
            (await author.GetFromJsonAsync<RestaurantDetailDto>($"/api/restaurants/{created.Slug}", TestData.Json))!.JointReview;

        (await author.PutAsJsonAsync(url, new SaveJointReviewCommand("Adoramos os dois."))).EnsureSuccessStatusCode();
        Assert.Equal("Adoramos os dois.", await ReadAsync());

        (await author.PutAsJsonAsync(url, new SaveJointReviewCommand(null))).EnsureSuccessStatusCode();
        Assert.Null(await ReadAsync());
    }

    [Fact]
    public async Task JointReview_SemLogin_Devolve401()
    {
        var response = await factory.CreateVisitorClient()
            .PutAsJsonAsync($"/api/restaurants/{Guid.NewGuid()}/reviews/joint", new SaveJointReviewCommand("Oi"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Upload_ArquivoQueNaoEImagem_Devolve400()
    {
        var author = await factory.CreateAuthorClientAsync();

        var response = await author.UploadAsync("<script>alert(1)</script>"u8.ToArray());

        await response.AssertProblemAsync(HttpStatusCode.BadRequest, "image.unsupported");
    }

    [Fact]
    public async Task Upload_SemLogin_Devolve401()
    {
        var response = await factory.CreateVisitorClient().UploadAsync(TestData.Jpeg);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Capa_TrocadaOuComRestauranteExcluido_ApagaAFotoAntiga()
    {
        var author = await factory.CreateAuthorClientAsync();
        var firstCover = await UploadCoverAsync(author);
        var secondCover = await UploadCoverAsync(author);
        var created = await author.CreateRestaurantAsync(TestData.Restaurant("Com Foto") with { CoverImageUrl = firstCover });

        await author.PutAsJsonAsync($"/api/restaurants/{created.Id}", TestData.Restaurant("Com Foto") with { CoverImageUrl = secondCover });
        Assert.False(File.Exists(PathOf(firstCover)));
        Assert.True(File.Exists(PathOf(secondCover)));

        await author.DeleteAsync($"/api/restaurants/{created.Id}");
        Assert.False(File.Exists(PathOf(secondCover)));
    }

    private static async Task<string> UploadCoverAsync(HttpClient author)
    {
        var response = await author.UploadAsync(TestData.Jpeg);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UploadResponse>())!.Url;
    }

    private string PathOf(string url) => Path.Combine(factory.UploadsPath, url["/uploads/".Length..]);
}

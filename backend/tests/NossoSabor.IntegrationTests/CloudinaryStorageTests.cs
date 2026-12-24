using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using NossoSabor.Api.Controllers;

namespace NossoSabor.IntegrationTests;

/// <summary>A API com as fotos no Cloudinary. O serviço é simulado: nenhum teste sai para a internet.</summary>
public sealed class CloudinaryStorageTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Secret = "segredo-de-teste";
    private const string PhotoUrl = "https://res.cloudinary.com/conta/image/upload/v1/nossosabor/0123456789abcdef0123456789abcdef.jpg";

    private static readonly (string, string)[] Settings =
    [
        ("Storage:Provider", "Cloudinary"),
        ("Storage:Cloudinary:CloudName", "conta"),
        ("Storage:Cloudinary:ApiKey", "123"),
        ("Storage:Cloudinary:ApiSecret", Secret),
    ];

    [Fact]
    public async Task Upload_DevolveAUrlDoCloudinary()
    {
        var cloudinary = new ExternalServiceStub(HttpStatusCode.OK, $$"""{"secure_url":"{{PhotoUrl}}"}""");
        var author = await factory.CreateAuthorClientAsync(cloudinary, Settings);

        var response = await author.UploadAsync(TestData.Jpeg);

        Assert.Equal(PhotoUrl, (await response.Content.ReadFromJsonAsync<UploadResponse>())?.Url);
        Assert.Equal("https://api.cloudinary.com/v1_1/conta/image/upload", Assert.Single(cloudinary.Requests).Url.ToString());
    }

    [Fact]
    public async Task Upload_PedeFotoMenorESemMetadados_EAssinaOPedido()
    {
        var cloudinary = new ExternalServiceStub(HttpStatusCode.OK, $$"""{"secure_url":"{{PhotoUrl}}"}""");
        var author = await factory.CreateAuthorClientAsync(cloudinary, Settings);

        await author.UploadAsync(TestData.Jpeg);

        var form = Assert.Single(cloudinary.Requests).Form;
        Assert.Equal("c_limit,fl_force_strip,h_1600,w_1600", form["transformation"]);
        Assert.Equal("123", form["api_key"]);
        Assert.DoesNotContain(Secret, form.Values);
        var signed = $"public_id={form["public_id"]}&timestamp={form["timestamp"]}&transformation={form["transformation"]}{Secret}";
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(signed))), form["signature"]);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, HttpStatusCode.BadRequest, "image.unreadable")]
    [InlineData(HttpStatusCode.Unauthorized, HttpStatusCode.ServiceUnavailable, "image.storage_unavailable")]
    [InlineData(HttpStatusCode.InternalServerError, HttpStatusCode.ServiceUnavailable, "image.storage_unavailable")]
    public async Task Upload_RecusadoPeloCloudinary_DevolveUmaMensagemClara(HttpStatusCode theirs, HttpStatusCode ours, string code)
    {
        var author = await factory.CreateAuthorClientAsync(new ExternalServiceStub(theirs), Settings);

        await (await author.UploadAsync(TestData.Jpeg)).AssertProblemAsync(ours, code);
    }

    [Fact]
    public async Task Upload_CloudinaryForaDoAr_DevolveUmaMensagemClara()
    {
        var offline = new ExternalServiceStub(_ => throw new HttpRequestException("sem conexão"));
        var author = await factory.CreateAuthorClientAsync(offline, Settings);

        await (await author.UploadAsync(TestData.Jpeg)).AssertProblemAsync(HttpStatusCode.ServiceUnavailable, "image.storage_unavailable");
    }

    [Fact]
    public async Task Capa_Trocada_ApagaAFotoAntigaNoCloudinary()
    {
        var cloudinary = new ExternalServiceStub(HttpStatusCode.OK);
        var author = await factory.CreateAuthorClientAsync(cloudinary, Settings);
        var command = TestData.Restaurant("Foto no Cloudinary") with { CoverImageUrl = PhotoUrl };
        var created = await author.CreateRestaurantAsync(command);

        await author.PutAsJsonAsync($"/api/restaurants/{created.Id}", command with { CoverImageUrl = null });

        var request = Assert.Single(cloudinary.Requests);
        Assert.EndsWith("/conta/image/destroy", request.Url.ToString(), StringComparison.Ordinal);
        Assert.Equal("nossosabor/0123456789abcdef0123456789abcdef", request.Form["public_id"]);
    }

    [Fact]
    public async Task Capa_DeOutroSite_NaoGeraPedidoDeExclusao()
    {
        var cloudinary = new ExternalServiceStub(HttpStatusCode.OK);
        var author = await factory.CreateAuthorClientAsync(cloudinary, Settings);
        var command = TestData.Restaurant("Foto de Fora") with { CoverImageUrl = "https://exemplo.com/foto.jpg" };
        var created = await author.CreateRestaurantAsync(command);

        (await author.DeleteAsync($"/api/restaurants/{created.Id}")).EnsureSuccessStatusCode();

        Assert.Empty(cloudinary.Requests);
    }

    [Fact]
    public async Task Capa_CloudinaryForaDoAr_NaoImpedeExcluirORestaurante()
    {
        var offline = new ExternalServiceStub(_ => throw new HttpRequestException("sem conexão"));
        var author = await factory.CreateAuthorClientAsync(offline, Settings);
        var created = await author.CreateRestaurantAsync(TestData.Restaurant("Excluído Mesmo Assim") with { CoverImageUrl = PhotoUrl });

        var response = await author.DeleteAsync($"/api/restaurants/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task SemAsChaves_AApiNaoInicia() =>
        await Assert.ThrowsAsync<OptionsValidationException>(() =>
            factory.CreateAuthorClientAsync(new ExternalServiceStub(HttpStatusCode.OK), ("Storage:Provider", "Cloudinary")));
}

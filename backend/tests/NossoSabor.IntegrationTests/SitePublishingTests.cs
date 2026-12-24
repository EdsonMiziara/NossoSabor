using System.Net;

namespace NossoSabor.IntegrationTests;

/// <summary>O aviso para a Vercel refazer as páginas. O serviço é simulado.</summary>
public sealed class SitePublishingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Secret = "segredo-do-hook";
    private const string Hook = $"https://api.vercel.com/v1/integrations/deploy/prj_teste/{Secret}";

    [Fact]
    public async Task Gravacao_AvisaAVercel()
    {
        var vercel = new ExternalServiceStub(HttpStatusCode.Created);
        var author = await factory.CreateAuthorClientAsync(vercel, ("SitePublishing:DeployHookUrl", Hook));

        await author.CreateRestaurantAsync(TestData.Restaurant("Avisa a Vercel"));

        var request = Assert.Single(vercel.Requests);
        Assert.Equal((HttpMethod.Post, Hook), (request.Method, request.Url.ToString()));
    }

    [Fact]
    public async Task SemEnderecoConfigurado_NaoFazNada()
    {
        var vercel = new ExternalServiceStub(HttpStatusCode.Created);
        var author = await factory.CreateAuthorClientAsync(vercel);

        await author.CreateRestaurantAsync(TestData.Restaurant("Sem Aviso"));

        Assert.Empty(vercel.Requests);
    }

    [Theory]
    [InlineData(false, "recusou")]
    [InlineData(true, "Falha ao pedir")]
    public async Task VercelComProblema_MantemAGravacaoERegistraSemOSegredo(bool offline, string expectedLog)
    {
        var vercel = offline
            ? new ExternalServiceStub(_ => throw new HttpRequestException("sem conexão"))
            : new ExternalServiceStub(HttpStatusCode.InternalServerError);
        using var log = new LogRecorder();
        var author = await factory.CreateAuthorClientAsync(
            vercel, log, ("SitePublishing:DeployHookUrl", Hook), ("Logging:LogLevel:Default", "Trace"));

        var created = await author.CreateRestaurantAsync(TestData.Restaurant($"Gravado Mesmo Assim {offline}"));

        Assert.Equal(HttpStatusCode.OK, (await author.GetAsync($"/api/restaurants/{created.Slug}")).StatusCode);
        Assert.Contains(expectedLog, log.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(Secret, log.Text, StringComparison.Ordinal);
    }
}

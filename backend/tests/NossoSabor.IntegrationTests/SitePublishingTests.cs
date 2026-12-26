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

        await TestData.WaitUntilAsync(() => vercel.Requests.Count > 0);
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

    [Fact]
    public async Task VercelLenta_NaoSeguraAGravacaoEJuntaOsAvisos()
    {
        using var release = new ManualResetEventSlim();
        var vercel = new ExternalServiceStub(_ =>
        {
            release.Wait(TimeSpan.FromSeconds(15));
            return new HttpResponseMessage(HttpStatusCode.Created);
        });
        var author = await factory.CreateAuthorClientAsync(vercel, ("SitePublishing:DeployHookUrl", Hook));

        // As gravações terminam com a Vercel ainda sem responder.
        await author.CreateRestaurantAsync(TestData.Restaurant("Lenta 1"));
        await TestData.WaitUntilAsync(() => vercel.Requests.Count == 1);
        await author.CreateRestaurantAsync(TestData.Restaurant("Lenta 2"));
        await author.CreateRestaurantAsync(TestData.Restaurant("Lenta 3"));
        Assert.False(release.IsSet);
        Assert.Single(vercel.Requests);

        release.Set();
        await TestData.WaitUntilAsync(() => vercel.Requests.Count == 2);
        await Task.Delay(300);
        Assert.Equal(2, vercel.Requests.Count);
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
        // A segunda tentativa também falha.
        await TestData.WaitUntilAsync(() => log.Text.Split(expectedLog).Length > 2);
        Assert.Equal(2, vercel.Requests.Count);
        Assert.DoesNotContain(Secret, log.Text, StringComparison.Ordinal);
    }
}

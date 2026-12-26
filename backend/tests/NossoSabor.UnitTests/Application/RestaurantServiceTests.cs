using NossoSabor.Application.Auth;
using NossoSabor.Application.Restaurants;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Domain.Users;

namespace NossoSabor.UnitTests.Application;

public class RestaurantServiceTests
{
    private readonly FakeRestaurantRepository _repository = new();
    private readonly FakeImageStorage _storage = new();
    private readonly FakeGeocoder _geocoder = new();
    private readonly FakeSitePublisher _publisher = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeCurrentUser _currentUser = new() { Id = UserId.New() };
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 10, 25, 12, 0, 0, TimeSpan.Zero));
    private readonly RestaurantService _restaurants;
    private readonly ReviewService _reviews;

    public RestaurantServiceTests()
    {
        var queries = new FakeRestaurantQueries(_repository);
        _restaurants = new RestaurantService(_repository, queries, new SlugGenerator(_repository),
            new RestaurantLocator(_geocoder), _currentUser, _storage, _publisher, _unitOfWork, _clock);
        _reviews = new ReviewService(_repository, queries, _currentUser, _publisher, _unitOfWork, _clock);
    }

    private static SaveRestaurantCommand Command(string name = "Cobbos Café", string? cover = null) =>
        new(name, "Cafeteria charmosa", "Cafeteria", "Uberaba", null, 2, cover, null, null, null);

    [Fact]
    public async Task Create_ComNomeRepetido_GeraSlugUnico()
    {
        await _restaurants.CreateAsync(Command());
        var second = await _restaurants.CreateAsync(Command());

        Assert.Equal("cobbos-cafe-2", second.Value.Slug);
        Assert.Equal(2, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Create_RegistraQuemAdicionou()
    {
        await _restaurants.CreateAsync(Command());

        Assert.Equal(_currentUser.Id, _repository.Restaurants[0].AddedById);
    }

    [Fact]
    public async Task Create_SemLogin_RetornaNaoAutenticado()
    {
        _currentUser.Id = null;

        var result = await _restaurants.CreateAsync(Command());

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
        Assert.Empty(_repository.Restaurants);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Update_RestauranteSemQuemAdicionou_SoRegistraQuandoAPessoaAssume(bool addedByMe)
    {
        var old = Restaurant.Create(new RestaurantDetails("Antigo", "Resumo"), Slug.Parse("antigo"), DateTime.UnixEpoch);
        _repository.Add(old);

        await _restaurants.UpdateAsync(old.Id.Value, Command() with { AddedByMe = addedByMe });

        Assert.Equal(addedByMe ? _currentUser.Id : null, old.AddedById);
    }

    [Fact]
    public async Task Update_PorOutraPessoa_MantemQuemAdicionou()
    {
        var creator = _currentUser.Id;
        var created = await _restaurants.CreateAsync(Command());
        _currentUser.Id = UserId.New();

        await _restaurants.UpdateAsync(created.Value.Id, Command() with { AddedByMe = true });

        Assert.Equal(creator, _repository.Restaurants[0].AddedById);
    }

    [Fact]
    public async Task Update_TrocandoCapa_RemoveImagemAntiga()
    {
        var created = await _restaurants.CreateAsync(Command(cover: "/uploads/antiga.jpg"));

        await _restaurants.UpdateAsync(created.Value.Id, Command(cover: "/uploads/nova.jpg"));

        Assert.Equal(["/uploads/antiga.jpg"], _storage.Deleted);
    }

    [Fact]
    public async Task Update_RestauranteInexistente_RetornaNotFound()
    {
        var result = await _restaurants.UpdateAsync(Guid.NewGuid(), Command());

        Assert.Equal(RestaurantErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task SaveMyReview_UsaAutorLogado()
    {
        var created = await _restaurants.CreateAsync(Command());
        var author = UserId.New();
        _currentUser.Id = author;

        var result = await _reviews.SaveMyReviewAsync(created.Value.Id, new SaveReviewCommand(4.5m, 5, null, null, null, "Ótimo", null));

        Assert.Equal(4.5m, result.Value.AverageRating);
        Assert.Equal(author, Assert.Single(_repository.Restaurants[0].Reviews).AuthorId);
    }

    [Fact]
    public async Task SaveMyReview_SemLogin_RetornaNaoAutenticado()
    {
        var created = await _restaurants.CreateAsync(Command());
        _currentUser.Id = null;

        var result = await _reviews.SaveMyReviewAsync(created.Value.Id, new SaveReviewCommand(4, null, null, null, null, null, null));

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }

    [Fact]
    public async Task DeleteMyReview_SemAvaliacao_RetornaReviewNotFound()
    {
        var created = await _restaurants.CreateAsync(Command());

        var result = await _reviews.DeleteMyReviewAsync(created.Value.Id);

        Assert.Equal(RestaurantErrors.ReviewNotFound, result.Error);
    }

    [Fact]
    public async Task CadaGravacao_PedeParaRefazerOSite()
    {
        var id = (await _restaurants.CreateAsync(Command())).Value.Id;
        await _restaurants.UpdateAsync(id, Command());
        await _reviews.SaveMyReviewAsync(id, new SaveReviewCommand(4, null, null, null, null, null, null));
        await _reviews.DeleteMyReviewAsync(id);
        await _restaurants.DeleteAsync(id);

        Assert.Equal(5, _publisher.Requests);
    }

    [Fact]
    public async Task GravacaoRecusada_NaoPedeParaRefazerOSite()
    {
        await _restaurants.UpdateAsync(Guid.NewGuid(), Command());
        await _restaurants.DeleteAsync(Guid.NewGuid());

        Assert.Equal(0, _publisher.Requests);
    }

    private static readonly Coordinates Centro = Coordinates.Create(-19.7472m, -47.9381m);
    private static readonly Coordinates Bairro = Coordinates.Create(-19.76m, -47.95m);

    private static SaveRestaurantCommand At(string? address, Coordinates? coordinates = null) =>
        Command() with { Address = address, Latitude = coordinates?.Latitude, Longitude = coordinates?.Longitude };

    private async Task<Guid> CreateAtCentroAsync()
    {
        _geocoder.Result = Centro;
        var created = await _restaurants.CreateAsync(At("Rua A, 1"));
        _geocoder.Searches.Clear();
        return created.Value.Id;
    }

    [Fact]
    public async Task Create_ComEndereco_BuscaAsCoordenadas()
    {
        _geocoder.Result = Centro;

        var created = await _restaurants.CreateAsync(At("Rua A, 1"));

        Assert.Equal((Centro.Latitude, Centro.Longitude), (created.Value.Latitude, created.Value.Longitude));
        Assert.Equal(["Rua A, 1, Uberaba"], _geocoder.Searches);
    }

    [Fact]
    public async Task Create_ComEnderecoNaoEncontrado_SalvaSemCoordenadas()
    {
        var created = await _restaurants.CreateAsync(At("Rua Que Não Existe"));

        Assert.True(created.IsSuccess);
        Assert.Null(created.Value.Latitude);
    }

    [Fact]
    public async Task Create_SemEndereco_NaoBusca()
    {
        await _restaurants.CreateAsync(At(null));

        Assert.Empty(_geocoder.Searches);
    }

    [Fact]
    public async Task Update_ComOMesmoEndereco_MantemAsCoordenadasSemBuscar()
    {
        var id = await CreateAtCentroAsync();

        var updated = await _restaurants.UpdateAsync(id, At(" Rua A, 1 "));

        Assert.Equal(Centro.Latitude, updated.Value.Latitude);
        Assert.Empty(_geocoder.Searches);
    }

    [Fact]
    public async Task Update_ComOutroEnderecoEAsCoordenadasAntigas_BuscaDeNovo()
    {
        var id = await CreateAtCentroAsync();
        _geocoder.Result = Bairro;

        var updated = await _restaurants.UpdateAsync(id, At("Rua B, 2", Centro));

        Assert.Equal(Bairro.Latitude, updated.Value.Latitude);
    }

    [Fact]
    public async Task Update_ComCoordenadasAjustadasAMao_UsaAsInformadas()
    {
        var id = await CreateAtCentroAsync();

        var updated = await _restaurants.UpdateAsync(id, At("Rua B, 2", Bairro));

        Assert.Equal(Bairro.Latitude, updated.Value.Latitude);
        Assert.Empty(_geocoder.Searches);
    }

    [Fact]
    public async Task Update_TirandoOEndereco_TiraDoMapa()
    {
        var id = await CreateAtCentroAsync();

        var updated = await _restaurants.UpdateAsync(id, At(null, Centro));

        Assert.Null(updated.Value.Latitude);
    }

    [Theory]
    [InlineData("Rua B, 2", "Uberaba")]
    [InlineData("Rua A, 1", "Uberlândia")]
    public async Task Update_ComEnderecoNovoNaoEncontrado_MantemAsCoordenadas(string address, string city)
    {
        var id = await CreateAtCentroAsync();
        _geocoder.Result = null; // também é o que devolve a busca desligada

        var updated = await _restaurants.UpdateAsync(id, At(address, Centro) with { City = city });

        Assert.Equal((Centro.Latitude, Centro.Longitude), (updated.Value.Latitude, updated.Value.Longitude));
    }

    [Fact]
    public async Task Update_MudandoACidadeDeQuemNaoTemEndereco_MantemAsCoordenadas()
    {
        var created = await _restaurants.CreateAsync(At(null, Centro));

        var updated = await _restaurants.UpdateAsync(created.Value.Id, At(null, Centro) with { City = "Uberlândia" });

        Assert.Equal(Centro.Latitude, updated.Value.Latitude);
    }

    [Fact]
    public async Task ConexaoPerdidaDepoisDeSalvar_ApagaAFotoERefazOSite()
    {
        var updatedId = (await _restaurants.CreateAsync(Command(cover: "/uploads/antiga.jpg"))).Value.Id;
        var deletedId = (await _restaurants.CreateAsync(Command(cover: "/uploads/outra.jpg"))).Value.Id;
        using var connection = new CancellationTokenSource();
        _unitOfWork.AfterSave = connection.Cancel;

        await _restaurants.UpdateAsync(updatedId, Command(cover: "/uploads/nova.jpg"), connection.Token);
        await _restaurants.DeleteAsync(deletedId, connection.Token);

        Assert.Equal(["/uploads/antiga.jpg", "/uploads/outra.jpg"], _storage.Deleted);
        Assert.Equal(4, _publisher.Requests);
    }
}

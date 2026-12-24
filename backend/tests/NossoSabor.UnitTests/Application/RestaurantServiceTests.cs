using NossoSabor.Application.Auth;
using NossoSabor.Application.Restaurants;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Domain.Users;

namespace NossoSabor.UnitTests.Application;

public class RestaurantServiceTests
{
    private readonly FakeRestaurantRepository _repository = new();
    private readonly FakeImageStorage _storage = new();
    private readonly FakeSitePublisher _publisher = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 10, 25, 12, 0, 0, TimeSpan.Zero));
    private readonly RestaurantService _restaurants;
    private readonly ReviewService _reviews;

    public RestaurantServiceTests()
    {
        var queries = new FakeRestaurantQueries(_repository);
        _restaurants = new RestaurantService(_repository, queries, new SlugGenerator(_repository), _storage, _publisher, _unitOfWork, _clock);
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

        var result = await _reviews.SaveMyReviewAsync(created.Value.Id, new SaveReviewCommand(4, null, null, null, null, null, null));

        Assert.Equal(AuthErrors.NotAuthenticated, result.Error);
    }

    [Fact]
    public async Task DeleteMyReview_SemAvaliacao_RetornaReviewNotFound()
    {
        var created = await _restaurants.CreateAsync(Command());
        _currentUser.Id = UserId.New();

        var result = await _reviews.DeleteMyReviewAsync(created.Value.Id);

        Assert.Equal(RestaurantErrors.ReviewNotFound, result.Error);
    }

    [Fact]
    public async Task CadaGravacao_PedeParaRefazerOSite()
    {
        _currentUser.Id = UserId.New();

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
}

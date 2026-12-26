using NossoSabor.Domain.Common;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Domain.Users;

namespace NossoSabor.UnitTests.Domain;

public class RestaurantTests
{
    private static readonly DateTime Now = new(2026, 10, 25, 12, 0, 0, DateTimeKind.Utc);
    private static readonly UserId Ele = UserId.New();
    private static readonly UserId Ela = UserId.New();

    private static Restaurant NewRestaurant(RestaurantDetails? details = null) =>
        Restaurant.Create(details ?? new RestaurantDetails("Cobbos Café", "Cafeteria charmosa"), Slug.FromText("Cobbos Café"), Now);

    private static ReviewContent Rating(decimal value) => new(Score.Create(value));

    [Fact]
    public void Create_ComDadosValidos_PreencheCampos()
    {
        var restaurant = NewRestaurant(new RestaurantDetails("  Cobbos Café ", "Cafeteria", City: "Uberaba", PriceLevel: PriceLevel.Moderate));

        Assert.Equal("Cobbos Café", restaurant.Name);
        Assert.Equal("Uberaba", restaurant.City);
        Assert.Equal(PriceLevel.Moderate, restaurant.PriceLevel);
        Assert.Null(restaurant.AverageRating);
    }

    [Fact]
    public void Create_SemNome_LancaDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => NewRestaurant(new RestaurantDetails(" ", "Resumo")));
        Assert.Equal("name.required", ex.Code);
    }

    [Fact]
    public void Create_ComVisitaNoFuturo_LancaDomainException() =>
        Assert.Throws<DomainException>(() =>
            NewRestaurant(new RestaurantDetails("Nome", "Resumo", VisitedOn: DateOnly.FromDateTime(Now).AddDays(1))));

    [Fact]
    public void Create_ComUrlInvalida_LancaDomainException() =>
        Assert.Throws<DomainException>(() =>
            NewRestaurant(new RestaurantDetails("Nome", "Resumo", InstagramUrl: "javascript:alert(1)")));

    [Fact]
    public void Create_ComTipoDeVisitaInexistente_LancaDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => NewRestaurant(new RestaurantDetails("Nome", "Resumo", VisitType: (VisitType)99)));
        Assert.Equal("visitType.invalid", ex.Code);
    }

    [Fact]
    public void WriteJointReview_NaoMudaAMediaDasNotas()
    {
        var restaurant = NewRestaurant();
        restaurant.ReviewBy(Ele, Rating(4), Now);

        restaurant.WriteJointReview("  Voltaremos juntos. ", Now);

        Assert.Equal(("Voltaremos juntos.", 4m), (restaurant.JointReview, restaurant.AverageRating));
    }

    [Fact]
    public void WriteJointReview_SemTexto_RemoveAAvaliacao()
    {
        var restaurant = NewRestaurant();
        restaurant.WriteJointReview("Voltaremos juntos.", Now);

        restaurant.WriteJointReview(" ", Now);

        Assert.Null(restaurant.JointReview);
    }

    [Fact]
    public void ReviewBy_DoisAutores_CalculaMedia()
    {
        var restaurant = NewRestaurant();

        restaurant.ReviewBy(Ele, Rating(4), Now);
        restaurant.ReviewBy(Ela, Rating(4.5m), Now);

        Assert.Equal(2, restaurant.Reviews.Count);
        Assert.Equal(4.3m, restaurant.AverageRating);
    }

    [Fact]
    public void ReviewBy_MesmoAutorDuasVezes_AtualizaEmVezDeDuplicar()
    {
        var restaurant = NewRestaurant();

        var primeira = restaurant.ReviewBy(Ele, Rating(3), Now);
        var segunda = restaurant.ReviewBy(Ele, Rating(5) with { Comment = "Melhorou!" }, Now.AddDays(1));

        Assert.Single(restaurant.Reviews);
        Assert.Same(primeira, segunda);
        Assert.Equal(5, segunda.Rating.Value);
        Assert.Equal("Melhorou!", segunda.Comment);
        Assert.Equal(Now, segunda.CreatedAt);
        Assert.Equal(Now.AddDays(1), segunda.UpdatedAt);
    }

    [Fact]
    public void RemoveReviewBy_RemoveApenasAvaliacaoDoAutor()
    {
        var restaurant = NewRestaurant();
        restaurant.ReviewBy(Ele, Rating(4), Now);
        restaurant.ReviewBy(Ela, Rating(5), Now);

        restaurant.RemoveReviewBy(Ele, Now);

        Assert.Equal(Ela, Assert.Single(restaurant.Reviews).AuthorId);
    }

    [Fact]
    public void RemoveReviewBy_SemAvaliacao_LancaDomainException() =>
        Assert.Throws<DomainException>(() => NewRestaurant().RemoveReviewBy(Ele, Now));
}

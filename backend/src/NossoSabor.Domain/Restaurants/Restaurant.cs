using NossoSabor.Domain.Common;
using NossoSabor.Domain.Users;

namespace NossoSabor.Domain.Restaurants;

public readonly record struct RestaurantId(Guid Value)
{
    public static RestaurantId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

/// <summary>Dados descritivos do restaurante (parameter object para criar/editar).</summary>
public sealed record RestaurantDetails(
    string Name,
    string Summary,
    string? Cuisine = null,
    string? City = null,
    string? Address = null,
    PriceLevel? PriceLevel = null,
    string? CoverImageUrl = null,
    string? InstagramUrl = null,
    string? MapsUrl = null,
    DateOnly? VisitedOn = null,
    VisitType? VisitType = null);

/// <summary>
/// Raiz do agregado: um restaurante visitado e as avaliações dos autores sobre ele.
/// Regra principal: cada autor tem no máximo uma avaliação por restaurante.
/// </summary>
public sealed class Restaurant : AggregateRoot<RestaurantId>
{
    public const int NameMaxLength = 120;
    public const int SummaryMaxLength = 1000;
    public const int CuisineMaxLength = 60;
    public const int CityMaxLength = 80;
    public const int AddressMaxLength = 200;
    public const int UrlMaxLength = 1024;
    public const int JointReviewMaxLength = 4000;

    private readonly List<Review> _reviews = [];

    private Restaurant() { } // EF Core

    private Restaurant(RestaurantId id, Slug slug, DateTime now)
    {
        Id = id;
        Slug = slug;
        CreatedAt = now;
    }

    public string Name { get; private set; } = null!;
    public Slug Slug { get; private set; } = null!;
    public string Summary { get; private set; } = null!;
    public string? Cuisine { get; private set; }
    public string? City { get; private set; }
    public string? Address { get; private set; }
    public PriceLevel? PriceLevel { get; private set; }
    public string? CoverImageUrl { get; private set; }
    public string? InstagramUrl { get; private set; }
    public string? MapsUrl { get; private set; }
    public DateOnly? VisitedOn { get; private set; }

    /// <summary>Null quando ninguém informou ainda.</summary>
    public VisitType? VisitType { get; private set; }

    /// <summary>Quem cadastrou. Null nos restaurantes de antes deste campo, até alguém assumir o cadastro.</summary>
    public UserId? AddedById { get; private set; }

    /// <summary>A opinião que os autores escrevem juntos. Não tem nota: a média usa só a avaliação de cada um.</summary>
    public string? JointReview { get; private set; }

    public Coordinates? Coordinates { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyCollection<Review> Reviews => _reviews.AsReadOnly();

    /// <summary>Média das notas gerais, arredondada para uma casa decimal.</summary>
    public decimal? AverageRating =>
        _reviews.Count == 0 ? null : Score.RoundAverage(_reviews.Average(r => r.Rating.Value));

    public static Restaurant Create(RestaurantDetails details, Slug slug, DateTime now)
    {
        var restaurant = new Restaurant(RestaurantId.New(), slug, now);
        restaurant.UpdateDetails(details, now);
        return restaurant;
    }

    public void UpdateDetails(RestaurantDetails details, DateTime now)
    {
        if (details.PriceLevel is { } price && !Enum.IsDefined(price))
            throw new DomainException("priceLevel.invalid", "Faixa de preço inválida.");

        if (details.VisitType is { } visitType && !Enum.IsDefined(visitType))
            throw new DomainException("visitType.invalid", "Escolha visitado ou delivery.");

        if (details.VisitedOn is { } visited && visited > DateOnly.FromDateTime(now))
            throw new DomainException("visitedOn.future", "A data da visita não pode estar no futuro.");

        Name = Guard.Required(details.Name, NameMaxLength, "name");
        Summary = Guard.Required(details.Summary, SummaryMaxLength, "summary");
        Cuisine = Guard.Optional(details.Cuisine, CuisineMaxLength, "cuisine");
        City = Guard.Optional(details.City, CityMaxLength, "city");
        Address = Guard.Optional(details.Address, AddressMaxLength, "address");
        PriceLevel = details.PriceLevel;
        CoverImageUrl = Guard.OptionalUrl(details.CoverImageUrl, UrlMaxLength, "coverImageUrl");
        InstagramUrl = Guard.OptionalUrl(details.InstagramUrl, UrlMaxLength, "instagramUrl");
        MapsUrl = Guard.OptionalUrl(details.MapsUrl, UrlMaxLength, "mapsUrl");
        VisitedOn = details.VisitedOn;
        VisitType = details.VisitType;
        UpdatedAt = now;
    }

    /// <summary>Registra quem cadastrou. Depois de registrado, não muda.</summary>
    public void MarkAddedBy(UserId userId) => AddedById ??= userId;

    public void ChangeSlug(Slug slug) => Slug = slug;

    /// <summary>Marca o restaurante no mapa; null tira ele de lá.</summary>
    public void PlaceAt(Coordinates? coordinates) => Coordinates = coordinates;

    /// <summary>Publica ou troca a avaliação conjunta; um texto vazio a remove.</summary>
    public void WriteJointReview(string? text, DateTime now)
    {
        JointReview = Guard.Optional(text, JointReviewMaxLength, "jointReview");
        UpdatedAt = now;
    }

    /// <summary>Cria a avaliação do autor ou atualiza a que ele já fez.</summary>
    public Review ReviewBy(UserId authorId, ReviewContent content, DateTime now)
    {
        var review = FindReviewBy(authorId);
        if (review is null)
        {
            review = new Review(Id, authorId, content, now);
            _reviews.Add(review);
        }
        else
        {
            review.Update(content, now);
        }

        UpdatedAt = now;
        return review;
    }

    public void RemoveReviewBy(UserId authorId, DateTime now)
    {
        var review = FindReviewBy(authorId)
            ?? throw new DomainException("review.not_found", "Você ainda não avaliou este restaurante.");

        _reviews.Remove(review);
        UpdatedAt = now;
    }

    public Review? FindReviewBy(UserId authorId) => _reviews.Find(r => r.AuthorId == authorId);
}

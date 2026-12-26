using NossoSabor.Domain.Common;
using NossoSabor.Domain.Users;

namespace NossoSabor.Domain.Restaurants;

public readonly record struct ReviewId(Guid Value)
{
    public static ReviewId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

/// <summary>O que um autor diz sobre o restaurante: nota geral, notas por critério e comentários.</summary>
public sealed record ReviewContent(
    Score Rating,
    Score? Food = null,
    Score? Service = null,
    Score? Ambience = null,
    Score? Value = null,
    string? Comment = null,
    string? HighlightDish = null);

/// <summary>
/// Avaliação de um autor. Faz parte do agregado <see cref="Restaurant"/> e só é alterada por ele.
/// </summary>
public sealed class Review : Entity<ReviewId>
{
    public const int CommentMaxLength = 4000;
    public const int HighlightDishMaxLength = 120;

    private Review() { } // EF Core

    internal Review(RestaurantId restaurantId, UserId authorId, ReviewContent content, DateTime now)
    {
        Id = ReviewId.New();
        RestaurantId = restaurantId;
        AuthorId = authorId;
        CreatedAt = now;
        Update(content, now);
    }

    public RestaurantId RestaurantId { get; private set; }
    public UserId AuthorId { get; private set; }

    public Score Rating { get; private set; } = null!;
    public Score? Food { get; private set; }
    public Score? Service { get; private set; }
    public Score? Ambience { get; private set; }
    public Score? Value { get; private set; }

    public string? Comment { get; private set; }
    public string? HighlightDish { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    internal void Update(ReviewContent content, DateTime now)
    {
        Rating = content.Rating ?? throw new DomainException("rating.required", "A nota geral é obrigatória.");
        Food = content.Food;
        Service = content.Service;
        Ambience = content.Ambience;
        Value = content.Value;
        Comment = Guard.Optional(content.Comment, CommentMaxLength, "comment");
        HighlightDish = Guard.Optional(content.HighlightDish, HighlightDishMaxLength, "highlightDish");
        UpdatedAt = now;
    }
}

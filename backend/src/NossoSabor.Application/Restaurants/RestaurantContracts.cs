using NossoSabor.Application.Common;
using NossoSabor.Domain.Restaurants;

namespace NossoSabor.Application.Restaurants;

// ---------- Comandos (escrita) ----------

/// <summary>
/// Sem latitude e longitude, a API busca as coordenadas pelo endereço.
/// Com elas, valem as informadas. Se o endereço mudar e elas forem as antigas, a API busca de novo
/// e só fica com as antigas quando não acha nada.
/// Quem cria fica registrado como quem adicionou. <c>AddedByMe</c> serve para assumir, na edição,
/// um restaurante que ainda não tem essa informação.
/// </summary>
public sealed record SaveRestaurantCommand(
    string Name,
    string Summary,
    string? Cuisine,
    string? City,
    string? Address,
    int? PriceLevel,
    string? CoverImageUrl,
    string? InstagramUrl,
    string? MapsUrl,
    DateOnly? VisitedOn,
    decimal? Latitude = null,
    decimal? Longitude = null,
    VisitType? VisitType = null,
    bool AddedByMe = false);

public sealed record SaveReviewCommand(
    decimal Rating,
    decimal? Food,
    decimal? Service,
    decimal? Ambience,
    decimal? Value,
    string? Comment,
    string? HighlightDish);

/// <summary>A avaliação que os autores escrevem juntos. Sem texto, ela é removida.</summary>
public sealed record SaveJointReviewCommand(string? Text);

// ---------- Consultas (leitura) ----------

public enum RestaurantSort
{
    Recent,
    Rating,
    Name,
}

public sealed record RestaurantListQuery(
    string? Search = null,
    string? Cuisine = null,
    string? City = null,
    RestaurantSort Sort = RestaurantSort.Recent,
    int Page = 1,
    int PageSize = 12)
{
    public const int MaxPageSize = 50;

    public int SafePage => Math.Max(1, Page);
    public int SafePageSize => Math.Clamp(PageSize, 1, MaxPageSize);
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed record RestaurantSummaryDto(
    Guid Id,
    string Slug,
    string Name,
    string Summary,
    string? Cuisine,
    string? City,
    int? PriceLevel,
    string? CoverImageUrl,
    DateOnly? VisitedOn,
    decimal? AverageRating,
    int ReviewCount,
    decimal? Latitude,
    decimal? Longitude);

public sealed record RestaurantDetailDto(
    Guid Id,
    string Slug,
    string Name,
    string Summary,
    string? Cuisine,
    string? City,
    string? Address,
    int? PriceLevel,
    string? CoverImageUrl,
    string? InstagramUrl,
    string? MapsUrl,
    DateOnly? VisitedOn,
    VisitType? VisitType,
    string? AddedByName,
    decimal? Latitude,
    decimal? Longitude,
    decimal? AverageRating,
    string? JointReview,
    IReadOnlyList<ReviewDto> Reviews,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record ReviewDto(
    Guid Id,
    Guid AuthorId,
    string AuthorName,
    string? AuthorAvatarUrl,
    string? AuthorTitle,
    decimal Rating,
    decimal? Food,
    decimal? Service,
    decimal? Ambience,
    decimal? Value,
    string? Comment,
    string? HighlightDish,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record StatsDto(
    int RestaurantCount,
    int ReviewedCount,
    int ReviewCount,
    decimal? AverageRating,
    string? FavoriteCuisine,
    IReadOnlyList<string> Cities);

/// <summary>Lado de leitura (CQRS): projeções otimizadas direto do banco, sem passar pelos agregados.</summary>
public interface IRestaurantQueries
{
    Task<PagedResult<RestaurantSummaryDto>> ListAsync(RestaurantListQuery query, CancellationToken cancellationToken = default);
    Task<RestaurantDetailDto?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<RestaurantDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetCuisinesAsync(CancellationToken cancellationToken = default);
    Task<StatsDto> GetStatsAsync(CancellationToken cancellationToken = default);
}

public static class RestaurantErrors
{
    public static readonly Error NotFound =
        Error.NotFound("restaurant.not_found", "Restaurante não encontrado.");

    public static readonly Error ReviewNotFound =
        Error.NotFound("review.not_found", "Você ainda não avaliou este restaurante.");
}

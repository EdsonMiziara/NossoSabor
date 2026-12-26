using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Common;
using NossoSabor.Application.Restaurants;
using NossoSabor.Domain.Common;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Domain.Users;

namespace NossoSabor.UnitTests.Application;

internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.Find(u => u.Id == id));

    public Task<User?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.Find(u => u.Email == email));

    public Task<bool> ExistsAsync(Email email, CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.Exists(u => u.Email == email));

    public void Add(User user) => Users.Add(user);
}

internal sealed class FakeRestaurantRepository : IRestaurantRepository
{
    public List<Restaurant> Restaurants { get; } = [];

    public Task<Restaurant?> GetByIdAsync(RestaurantId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Restaurants.Find(r => r.Id == id));

    public Task<bool> SlugExistsAsync(Slug slug, RestaurantId? ignoring = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(Restaurants.Exists(r => r.Slug == slug && r.Id != ignoring));

    public Task<bool> AnyAsync(CancellationToken cancellationToken = default) => Task.FromResult(Restaurants.Count > 0);

    public void Add(Restaurant restaurant) => Restaurants.Add(restaurant);

    public void Remove(Restaurant restaurant) => Restaurants.Remove(restaurant);
}

/// <summary>Lado de leitura mínimo, montado a partir do repositório fake.</summary>
internal sealed class FakeRestaurantQueries(FakeRestaurantRepository repository) : IRestaurantQueries
{
    public Task<RestaurantDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(repository.Restaurants.Find(r => r.Id.Value == id) is { } r
            ? new RestaurantDetailDto(r.Id.Value, r.Slug.Value, r.Name, r.Summary, r.Cuisine, r.City, r.Address,
                (int?)r.PriceLevel, r.CoverImageUrl, r.InstagramUrl, r.MapsUrl, r.VisitedOn, r.VisitType, r.AddedById?.ToString(),
                r.Coordinates?.Latitude, r.Coordinates?.Longitude, r.AverageRating, r.JointReview, [],
                r.CreatedAt, r.UpdatedAt)
            : null);

    public Task<RestaurantDetailDto?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<PagedResult<RestaurantSummaryDto>> ListAsync(RestaurantListQuery query, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<string>> GetCuisinesAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<StatsDto> GetStatsAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int Saves { get; private set; }
    public Action? AfterSave { get; set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        Saves++;
        AfterSave?.Invoke();
        return Task.CompletedTask;
    }
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public UserId? Id { get; set; }
}

/// <summary>"Hash" reversível, suficiente para testar o fluxo sem custo de PBKDF2.</summary>
internal sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hashed:{password}";

    public bool Verify(string passwordHash, string password) => passwordHash == Hash(password);
}

internal sealed class FakeTokenService : ITokenService
{
    public AccessToken CreateFor(User user) => new($"token-for-{user.Id}", DateTime.UnixEpoch);
}

internal sealed class FakeImageStorage : IImageStorage
{
    public List<string> Deleted { get; } = [];

    public Task<Result<string>> SaveAsync(Stream content, ImageFormat format, CancellationToken cancellationToken = default) =>
        Task.FromResult(Result<string>.Success($"/uploads/test{format.Extension}"));

    public Task DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Deleted.Add(url);
        return Task.CompletedTask;
    }
}

internal sealed class FakeGeocoder : IGeocoder
{
    public Coordinates? Result { get; set; }
    public List<string> Searches { get; } = [];

    public Task<Coordinates?> FindAsync(string address, string? city, CancellationToken cancellationToken = default)
    {
        Searches.Add($"{address}, {city}");
        return Task.FromResult(Result);
    }
}

internal sealed class FakeSitePublisher : ISitePublisher
{
    public int Requests { get; private set; }

    public Task RequestRebuildAsync()
    {
        Requests++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeEmailLinkRepository : IEmailLinkRepository
{
    public List<EmailLink> Links { get; } = [];

    public Task<EmailLink?> FindAsync(string codeHash, CancellationToken cancellationToken = default) =>
        Task.FromResult(Links.Find(l => l.CodeHash == codeHash));

    public Task<IReadOnlyList<EmailLink>> ListByUserAsync(UserId userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<EmailLink>>(Links.FindAll(l => l.UserId == userId));

    public void Add(EmailLink link) => Links.Add(link);

    public void Remove(IEnumerable<EmailLink> links)
    {
        foreach (var link in links.ToList()) Links.Remove(link);
    }
}

internal sealed class FakeMailer : IAccountMailer
{
    public bool IsEnabled { get; set; }
    public List<AccountEmail> Sent { get; } = [];

    public void Queue(AccountEmail email) => Sent.Add(email);
}

internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

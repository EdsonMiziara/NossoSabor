using Microsoft.EntityFrameworkCore;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Domain.Users;

namespace NossoSabor.Infrastructure.Persistence;

internal sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

    public Task<bool> ExistsAsync(Email email, CancellationToken cancellationToken = default) =>
        db.Users.AnyAsync(u => u.Email == email, cancellationToken);

    public void Add(User user) => db.Users.Add(user);
}

internal sealed class EmailLinkRepository(AppDbContext db) : IEmailLinkRepository
{
    public Task<EmailLink?> FindAsync(string codeHash, CancellationToken cancellationToken = default) =>
        db.EmailLinks.FirstOrDefaultAsync(l => l.CodeHash == codeHash, cancellationToken);

    public async Task<IReadOnlyList<EmailLink>> ListByUserAsync(UserId userId, CancellationToken cancellationToken = default) =>
        await db.EmailLinks.Where(l => l.UserId == userId).ToListAsync(cancellationToken);

    public void Add(EmailLink link) => db.EmailLinks.Add(link);

    public void Remove(IEnumerable<EmailLink> links) => db.EmailLinks.RemoveRange(links);
}

internal sealed class RestaurantRepository(AppDbContext db) : IRestaurantRepository
{
    public Task<Restaurant?> GetByIdAsync(RestaurantId id, CancellationToken cancellationToken = default) =>
        db.Restaurants.Include(r => r.Reviews).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<bool> SlugExistsAsync(Slug slug, RestaurantId? ignoring = null, CancellationToken cancellationToken = default) =>
        ignoring is { } id
            ? db.Restaurants.AnyAsync(r => r.Slug == slug && r.Id != id, cancellationToken)
            : db.Restaurants.AnyAsync(r => r.Slug == slug, cancellationToken);

    public Task<bool> AnyAsync(CancellationToken cancellationToken = default) =>
        db.Restaurants.AnyAsync(cancellationToken);

    public void Add(Restaurant restaurant) => db.Restaurants.Add(restaurant);

    public void Remove(Restaurant restaurant) => db.Restaurants.Remove(restaurant);
}

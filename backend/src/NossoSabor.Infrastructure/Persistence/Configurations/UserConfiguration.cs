using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NossoSabor.Domain.Users;

namespace NossoSabor.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).HasConversion(id => id.Value, value => new UserId(value)).ValueGeneratedNever();

        builder.Property(u => u.Email)
            .HasConversion(email => email.Value, value => Email.Create(value))
            .HasMaxLength(Email.MaxLength)
            .IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.EmailConfirmed).HasDefaultValue(false);

        builder.Property(u => u.DisplayName).HasMaxLength(User.DisplayNameMaxLength).IsRequired();
        builder.Property(u => u.PasswordHash).IsRequired();
        builder.Property(u => u.AvatarUrl).HasMaxLength(User.UrlMaxLength);
        builder.Property(u => u.InstagramUrl).HasMaxLength(User.UrlMaxLength);
        builder.Property(u => u.Title).HasMaxLength(User.TitleMaxLength);
        builder.Property(u => u.Bio).HasMaxLength(User.BioMaxLength);
        builder.Property(u => u.FavoriteCuisine).HasMaxLength(User.FavoriteMaxLength);
        builder.Property(u => u.FavoriteDish).HasMaxLength(User.FavoriteMaxLength);

        // Sem papel informado, a conta fica com o que pode menos.
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(20).HasDefaultValue(UserRole.Member).HasSentinel(UserRole.Member);
        builder.Property(u => u.IsBlocked).HasDefaultValue(false);

        // O banco garante que só existe um superadmin.
        builder.HasIndex(u => u.Role).IsUnique().HasFilter($"[{nameof(User.Role)}] = '{nameof(UserRole.SuperAdmin)}'");
    }
}

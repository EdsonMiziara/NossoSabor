using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Domain.Users;

namespace NossoSabor.Infrastructure.Persistence.Configurations;

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("Reviews");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasConversion(id => id.Value, value => new ReviewId(value)).ValueGeneratedNever();
        builder.Property(r => r.RestaurantId).HasConversion(id => id.Value, value => new RestaurantId(value));
        builder.Property(r => r.AuthorId).HasConversion(id => id.Value, value => new UserId(value));

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(r => r.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Regra do agregado reforçada no banco: uma avaliação por autor por restaurante.
        builder.HasIndex(r => new { r.RestaurantId, r.AuthorId }).IsUnique();

        builder.ComplexProperty(r => r.Rating, score => MapScore(score, "Rating"));
        builder.ComplexProperty(r => r.Food, score => MapScore(score, "Food"));
        builder.ComplexProperty(r => r.Service, score => MapScore(score, "Service"));
        builder.ComplexProperty(r => r.Ambience, score => MapScore(score, "Ambience"));
        builder.ComplexProperty(r => r.Value, score => MapScore(score, "Value"));

        builder.Property(r => r.Comment).HasMaxLength(Review.CommentMaxLength);
        builder.Property(r => r.HighlightDish).HasMaxLength(Review.HighlightDishMaxLength);
    }

    private static void MapScore(ComplexPropertyBuilder<Score> score, string column) =>
        score.Property(s => s.Value).HasColumnName(column).HasPrecision(2, 1);
}

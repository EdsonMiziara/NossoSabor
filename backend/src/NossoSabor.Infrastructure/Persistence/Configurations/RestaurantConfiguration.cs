using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NossoSabor.Domain.Restaurants;
using NossoSabor.Domain.Users;

namespace NossoSabor.Infrastructure.Persistence.Configurations;

internal sealed class RestaurantConfiguration : IEntityTypeConfiguration<Restaurant>
{
    public void Configure(EntityTypeBuilder<Restaurant> builder)
    {
        builder.ToTable("Restaurants");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasConversion(id => id.Value, value => new RestaurantId(value)).ValueGeneratedNever();

        builder.Property(r => r.Slug)
            .HasConversion(slug => slug.Value, value => Slug.Parse(value))
            .HasMaxLength(Slug.MaxLength)
            .IsRequired();
        builder.HasIndex(r => r.Slug).IsUnique();

        builder.Property(r => r.Name).HasMaxLength(Restaurant.NameMaxLength).IsRequired();
        builder.Property(r => r.Summary).HasMaxLength(Restaurant.SummaryMaxLength).IsRequired();
        builder.Property(r => r.Cuisine).HasMaxLength(Restaurant.CuisineMaxLength);
        builder.Property(r => r.City).HasMaxLength(Restaurant.CityMaxLength);
        builder.Property(r => r.Address).HasMaxLength(Restaurant.AddressMaxLength);
        builder.Property(r => r.CoverImageUrl).HasMaxLength(Restaurant.UrlMaxLength);
        builder.Property(r => r.InstagramUrl).HasMaxLength(Restaurant.UrlMaxLength);
        builder.Property(r => r.MapsUrl).HasMaxLength(Restaurant.UrlMaxLength);

        builder.Property(r => r.JointReview).HasMaxLength(Restaurant.JointReviewMaxLength);
        builder.Property(r => r.VisitType).HasConversion<string>().HasMaxLength(20);

        builder.Property(r => r.AddedById).HasConversion(id => id!.Value.Value, value => new UserId(value));
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(r => r.AddedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ComplexProperty(r => r.Coordinates, coordinates =>
        {
            coordinates.Property(c => c.Latitude).HasColumnName("Latitude").HasPrecision(9, Coordinates.DecimalPlaces);
            coordinates.Property(c => c.Longitude).HasColumnName("Longitude").HasPrecision(9, Coordinates.DecimalPlaces);
        });

        builder.Ignore(r => r.AverageRating);

        builder.HasMany(r => r.Reviews)
            .WithOne()
            .HasForeignKey(r => r.RestaurantId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Reviews).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

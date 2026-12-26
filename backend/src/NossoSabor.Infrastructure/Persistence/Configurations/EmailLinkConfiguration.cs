using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NossoSabor.Domain.Users;

namespace NossoSabor.Infrastructure.Persistence.Configurations;

internal sealed class EmailLinkConfiguration : IEntityTypeConfiguration<EmailLink>
{
    public void Configure(EntityTypeBuilder<EmailLink> builder)
    {
        builder.ToTable("EmailLinks");
        builder.HasKey(l => l.CodeHash);
        builder.Property(l => l.CodeHash).HasMaxLength(EmailLink.CodeHashLength).IsUnicode(false).IsFixedLength();
        builder.Property(l => l.UserId).HasConversion(id => id.Value, value => new UserId(value));
        builder.Property(l => l.Purpose).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Email)
            .HasConversion(email => email.Value, value => Email.Create(value))
            .HasMaxLength(Email.MaxLength)
            .IsRequired();

        builder.HasOne<User>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

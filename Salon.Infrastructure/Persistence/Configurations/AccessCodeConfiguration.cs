using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

public class AccessCodeConfiguration : IEntityTypeConfiguration<AccessCode>
{
    public void Configure(EntityTypeBuilder<AccessCode> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Purpose).IsRequired().HasMaxLength(20);
        builder.Property(c => c.PhoneDigits).IsRequired().HasMaxLength(15);
        builder.Property(c => c.CodeHash).IsRequired().HasMaxLength(64);
        builder.Property(c => c.ExpiresAt).IsRequired();
        builder.Property(c => c.CreatedAt).IsRequired();
        builder.HasIndex(c => new { c.Purpose, c.PhoneDigits });
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

public class LookPostConfiguration : IEntityTypeConfiguration<LookPost>
{
    public void Configure(EntityTypeBuilder<LookPost> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.AuthorName).IsRequired().HasMaxLength(80);
        builder.Property(p => p.Caption).IsRequired().HasMaxLength(500);
        builder.Property(p => p.StoredFileName).IsRequired().HasMaxLength(80);
        builder.Property(p => p.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Status).IsRequired().HasMaxLength(20);
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.HasIndex(p => p.Status);
    }
}

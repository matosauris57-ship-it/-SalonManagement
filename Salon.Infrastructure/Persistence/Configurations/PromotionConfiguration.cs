using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

public class PromotionConfiguration : IEntityTypeConfiguration<Promotion>
{
    public void Configure(EntityTypeBuilder<Promotion> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Title).IsRequired().HasMaxLength(80);
        builder.Property(p => p.Detail).IsRequired().HasMaxLength(500);
        builder.Property(p => p.StartsOn).IsRequired(false);
        builder.Property(p => p.EndsOn).IsRequired(false);
        builder.Property(p => p.IsActive).IsRequired();
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.MailedAt).IsRequired(false);
        builder.Property(p => p.MailedCount).IsRequired().HasDefaultValue(0);
    }
}

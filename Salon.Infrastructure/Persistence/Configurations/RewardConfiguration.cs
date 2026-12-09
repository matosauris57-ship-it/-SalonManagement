using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

public class RewardOfferConfiguration : IEntityTypeConfiguration<RewardOffer>
{
    public void Configure(EntityTypeBuilder<RewardOffer> builder)
    {
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Name).IsRequired().HasMaxLength(80);
        builder.Property(o => o.Description).IsRequired().HasMaxLength(400);
        builder.Property(o => o.PointCost).IsRequired();
        builder.Property(o => o.IsActive).IsRequired();
        builder.Property(o => o.ImageFileName).HasMaxLength(80);
        builder.Property(o => o.ImageContentType).HasMaxLength(100);
        builder.Property(o => o.SortOrder).IsRequired();
        builder.Property(o => o.CreatedAt).IsRequired();
    }
}

public class RewardRedemptionConfiguration : IEntityTypeConfiguration<RewardRedemption>
{
    public void Configure(EntityTypeBuilder<RewardRedemption> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.OfferName).IsRequired().HasMaxLength(80);
        builder.Property(r => r.PointCost).IsRequired();
        builder.Property(r => r.PercentCost).IsRequired();
        builder.Property(r => r.Status).IsRequired().HasMaxLength(20);
        builder.Property(r => r.CreatedAt).IsRequired();
        builder.HasIndex(r => r.CustomerId);
        builder.HasIndex(r => r.OfferId);
        builder.HasOne<Customer>().WithMany().HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RewardOffer>().WithMany().HasForeignKey(r => r.OfferId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class RewardSessionConfiguration : IEntityTypeConfiguration<RewardSession>
{
    public void Configure(EntityTypeBuilder<RewardSession> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.TokenHash).IsRequired().HasMaxLength(64);
        builder.HasIndex(s => s.TokenHash).IsUnique();
        builder.HasIndex(s => s.CustomerId);
        builder.Property(s => s.ExpiresAt).IsRequired();
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.HasOne<Customer>().WithMany().HasForeignKey(s => s.CustomerId).OnDelete(DeleteBehavior.Cascade);
    }
}

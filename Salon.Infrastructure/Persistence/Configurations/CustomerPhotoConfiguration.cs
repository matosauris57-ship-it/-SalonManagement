using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

public class CustomerPhotoConfiguration : IEntityTypeConfiguration<CustomerPhoto>
{
    public void Configure(EntityTypeBuilder<CustomerPhoto> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Caption).IsRequired().HasMaxLength(200);
        builder.Property(p => p.StoredFileName).IsRequired().HasMaxLength(80);
        builder.Property(p => p.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(p => p.TakenOn).IsRequired();
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.HasIndex(p => p.CustomerId);

        builder.HasOne(p => p.Customer)
            .WithMany()
            .HasForeignKey(p => p.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

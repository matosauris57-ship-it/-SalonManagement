using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.HasKey(b => b.Id);

        builder.Property(b => b.TotalPrice).HasPrecision(18, 2).IsRequired();
        builder.Property(b => b.BookingDate).IsRequired();
        builder.Property(b => b.StartTime).IsRequired();
        builder.Property(b => b.EndTime).IsRequired();
        builder.Property(b => b.Status).IsRequired().HasConversion<string>();
        builder.Property(b => b.Notes).HasMaxLength(500);
        builder.Property(b => b.LoyaltyStarPercent).IsRequired(false);
        builder.Property(b => b.RowVersion).IsRowVersion();

        builder.Property(b => b.CreatedAt).IsRequired();
        builder.Property(b => b.CreatedBy).IsRequired();
        builder.Property(b => b.UpdatedAt).IsRequired(false);
        builder.Property(b => b.UpdatedBy).IsRequired(false);
        builder.Property(b => b.DeletedBy).IsRequired(false);
        builder.Property(b => b.DeletedAt).IsRequired(false);
        builder.Property(b => b.IsDeleted).IsRequired().HasDefaultValue(false);

        builder.HasOne(b => b.Customer)
            .WithMany()
            .HasForeignKey(b => b.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Staff)
            .WithMany()
            .HasForeignKey(b => b.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Service)
            .WithMany()
            .HasForeignKey(b => b.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(b => new { b.StaffId, b.BookingDate, b.IsDeleted });
        builder.HasIndex(b => new { b.StaffId, b.BookingDate, b.StartTime, b.EndTime });
    }
}

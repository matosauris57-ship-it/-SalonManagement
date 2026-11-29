using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

public class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.AmountPaid).HasPrecision(18, 2).IsRequired();
        builder.Property(s => s.PaymentMethod).IsRequired().HasMaxLength(20);
        builder.Property(s => s.Status).IsRequired().HasConversion<string>();
        builder.Property(s => s.PaidAt).IsRequired();
        builder.Property(s => s.Notes).HasMaxLength(500);
        builder.Property(s => s.ProcessedByStaffId).IsRequired(false);
        builder.Property(s => s.OriginalSaleId).IsRequired(false);

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired(false);
        builder.Property(s => s.UpdatedBy).IsRequired(false);

        builder.Ignore(s => s.IsDeleted);
        builder.Ignore(s => s.DeletedAt);
        builder.Ignore(s => s.DeletedBy);

        builder.HasOne<Booking>()
            .WithMany()
            .HasForeignKey(s => s.BookingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Staff>()
            .WithMany()
            .HasForeignKey(s => s.ProcessedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(s => s.BookingId);
    }
}

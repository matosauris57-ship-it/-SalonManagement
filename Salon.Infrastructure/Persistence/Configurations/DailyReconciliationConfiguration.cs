using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

public class DailyReconciliationConfiguration : IEntityTypeConfiguration<DailyReconciliation>
{
    public void Configure(EntityTypeBuilder<DailyReconciliation> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BusinessDate).HasColumnType("date");
        builder.Property(x => x.GrossRevenue).HasPrecision(18, 2);
        builder.Property(x => x.TotalRefunded).HasPrecision(18, 2);
        builder.Property(x => x.TotalVoided).HasPrecision(18, 2);
        builder.Property(x => x.NetRevenue).HasPrecision(18, 2);
        builder.Property(x => x.CashNet).HasPrecision(18, 2);
        builder.Property(x => x.CardNet).HasPrecision(18, 2);
        builder.Property(x => x.EftNet).HasPrecision(18, 2);
        builder.Property(x => x.VoucherNet).HasPrecision(18, 2);
        builder.Property(x => x.OpeningFloat).HasPrecision(18, 2);
        builder.Property(x => x.ExpectedCash).HasPrecision(18, 2);
        builder.Property(x => x.CountedCash).HasPrecision(18, 2);
        builder.Property(x => x.Variance).HasPrecision(18, 2);
        builder.Property(x => x.ClosedByEmail).IsRequired().HasMaxLength(256);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.BranchId, x.BusinessDate }).IsUnique();
        builder.HasIndex(x => x.BranchId);
    }
}

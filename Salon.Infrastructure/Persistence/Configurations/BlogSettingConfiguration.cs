using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

public class BlogSettingConfiguration : IEntityTypeConfiguration<BlogSetting>
{
    public void Configure(EntityTypeBuilder<BlogSetting> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.About).IsRequired().HasMaxLength(800);
    }
}

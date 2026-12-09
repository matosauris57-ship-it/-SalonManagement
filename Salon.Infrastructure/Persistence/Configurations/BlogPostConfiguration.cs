using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

public class BlogPostConfiguration : IEntityTypeConfiguration<BlogPost>
{
    public void Configure(EntityTypeBuilder<BlogPost> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Title).IsRequired().HasMaxLength(160);
        builder.Property(p => p.Slug).IsRequired().HasMaxLength(180);
        builder.Property(p => p.Excerpt).IsRequired().HasMaxLength(400);
        builder.Property(p => p.Body).IsRequired();
        builder.Property(p => p.AuthorName).IsRequired().HasMaxLength(80);
        builder.Property(p => p.Tags).IsRequired().HasMaxLength(300);
        builder.Property(p => p.CoverFileName).HasMaxLength(80);
        builder.Property(p => p.CoverContentType).HasMaxLength(100);
        builder.Property(p => p.AuthorPhotoFileName).HasMaxLength(80);
        builder.Property(p => p.AuthorPhotoContentType).HasMaxLength(100);
        builder.Property(p => p.ShowAuthorPhoto).IsRequired();
        builder.Property(p => p.Status).IsRequired().HasMaxLength(20);
        builder.Property(p => p.PublishedAt).IsRequired();
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.HasIndex(p => p.Slug).IsUnique();
        builder.HasIndex(p => p.Status);
        builder.HasIndex(p => p.CategoryId);
        builder.HasOne<BlogCategory>().WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}

using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Repositories;

public class BlogRepository : IBlogRepository
{
    private readonly SalonDbContext _context;

    public BlogRepository(SalonDbContext context) => _context = context;

    public async Task AddPostAsync(BlogPost post) => await _context.BlogPosts.AddAsync(post);

    public Task<BlogPost?> GetPostAsync(int id) =>
        _context.BlogPosts.FirstOrDefaultAsync(p => p.Id == id);

    public Task<BlogPost?> GetBySlugAsync(string slug) =>
        _context.BlogPosts.FirstOrDefaultAsync(p => p.Slug == slug);

    public Task<bool> SlugTakenAsync(string slug, int? exceptId) =>
        _context.BlogPosts.AnyAsync(p => p.Slug == slug && (exceptId == null || p.Id != exceptId));

    public async Task<IReadOnlyList<BlogPost>> ListPostsAsync() =>
        await _context.BlogPosts.AsNoTracking().OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.Id).ToListAsync();

    public Task DeletePostAsync(BlogPost post)
    {
        _context.BlogPosts.Remove(post);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<BlogCategory>> ListCategoriesAsync() =>
        await _context.BlogCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public Task<BlogCategory?> GetCategoryAsync(int id) =>
        _context.BlogCategories.FirstOrDefaultAsync(c => c.Id == id);

    public Task<bool> CategorySlugTakenAsync(string slug) =>
        _context.BlogCategories.AnyAsync(c => c.Slug == slug);

    public Task<int> CountPostsAsync(int categoryId) =>
        _context.BlogPosts.CountAsync(p => p.CategoryId == categoryId);

    public async Task AddCategoryAsync(BlogCategory category) => await _context.BlogCategories.AddAsync(category);

    public Task DeleteCategoryAsync(BlogCategory category)
    {
        _context.BlogCategories.Remove(category);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<BlogComment>> ListCommentsAsync(int postId) =>
        await _context.BlogComments.AsNoTracking()
            .Where(c => c.PostId == postId)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync();

    public async Task<IReadOnlyDictionary<int, int>> CommentCountsAsync()
    {
        var rows = await _context.BlogComments.AsNoTracking()
            .GroupBy(c => c.PostId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();
        return rows.ToDictionary(r => r.Key, r => r.Count);
    }

    public async Task AddCommentAsync(BlogComment comment) => await _context.BlogComments.AddAsync(comment);

    public Task<BlogComment?> GetCommentAsync(int id) =>
        _context.BlogComments.FirstOrDefaultAsync(c => c.Id == id);

    public Task DeleteCommentAsync(BlogComment comment)
    {
        _context.BlogComments.Remove(comment);
        return Task.CompletedTask;
    }

    public Task<BlogSetting?> GetSettingAsync() =>
        _context.BlogSettings.OrderBy(s => s.Id).FirstOrDefaultAsync();

    public async Task AddSettingAsync(BlogSetting setting) => await _context.BlogSettings.AddAsync(setting);

    public Task SaveAsync() => _context.SaveChangesAsync();
}

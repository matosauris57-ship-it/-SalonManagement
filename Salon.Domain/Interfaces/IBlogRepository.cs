using Salon.Domain.Entities;

namespace Salon.Domain.Interfaces;

public interface IBlogRepository
{
    Task AddPostAsync(BlogPost post);
    Task<BlogPost?> GetPostAsync(int id);
    Task<BlogPost?> GetBySlugAsync(string slug);
    Task<bool> SlugTakenAsync(string slug, int? exceptId);
    Task<IReadOnlyList<BlogPost>> ListPostsAsync();
    Task DeletePostAsync(BlogPost post);

    Task<IReadOnlyList<BlogCategory>> ListCategoriesAsync();
    Task<BlogCategory?> GetCategoryAsync(int id);
    Task<bool> CategorySlugTakenAsync(string slug);
    Task<int> CountPostsAsync(int categoryId);
    Task AddCategoryAsync(BlogCategory category);
    Task DeleteCategoryAsync(BlogCategory category);

    Task<IReadOnlyList<BlogComment>> ListCommentsAsync(int postId);
    Task<IReadOnlyDictionary<int, int>> CommentCountsAsync();
    Task AddCommentAsync(BlogComment comment);
    Task<BlogComment?> GetCommentAsync(int id);
    Task DeleteCommentAsync(BlogComment comment);

    Task<BlogSetting?> GetSettingAsync();
    Task AddSettingAsync(BlogSetting setting);
    Task SaveAsync();
}

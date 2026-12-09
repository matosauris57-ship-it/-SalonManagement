using System.Globalization;
using System.Text;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Blog;

public sealed record BlogCard(
    int Id,
    string Slug,
    string Title,
    string Excerpt,
    string AuthorName,
    DateTime PublishedAt,
    int CommentCount,
    string CategoryName,
    string CategorySlug,
    bool HasCover);

public sealed record BlogCategoryItem(int Id, string Name, string Slug, int Count);

public sealed record BlogSidebar(
    IReadOnlyList<BlogCategoryItem> Categories,
    IReadOnlyList<BlogCard> Recent,
    IReadOnlyList<string> Tags,
    string About);

public sealed record BlogListPage(IReadOnlyList<BlogCard> Posts, BlogSidebar Sidebar);

public sealed record BlogCommentItem(int Id, string AuthorName, string Body, DateTime CreatedAt);

public sealed record BlogArticle(
    int Id,
    string Slug,
    string Title,
    string Excerpt,
    string Body,
    string AuthorName,
    DateTime PublishedAt,
    int CommentCount,
    string CategoryName,
    string CategorySlug,
    IReadOnlyList<string> Tags,
    bool HasCover,
    IReadOnlyList<BlogCommentItem> Comments,
    IReadOnlyList<BlogContentBlock> Blocks,
    bool ShowAuthorPhoto);

public sealed record BlogArticlePage(BlogArticle Article, BlogSidebar Sidebar);

public sealed record AdminBlogPost(
    int Id,
    string Title,
    string Slug,
    string Excerpt,
    string AuthorName,
    string Tags,
    string Status,
    DateTime PublishedAt,
    int CategoryId,
    string CategoryName,
    int CommentCount,
    bool HasCover,
    bool HasAuthorPhoto,
    bool ShowAuthorPhoto);

public sealed record AdminBlogDetail(
    AdminBlogPost Post,
    string Body,
    IReadOnlyList<BlogCommentItem> Comments);

public sealed record BlogCover(string FileName, string ContentType, bool Published, bool Inline);

public sealed record BlogStoredFile(string FileName, string ContentType, bool CachePublic);

public sealed class BlogService
{
    private readonly IBlogRepository _blog;

    public BlogService(IBlogRepository blog) => _blog = blog;

    public async Task<BlogListPage> PublicListAsync(string? q, string? category, string? tag)
    {
        var (published, sidebar) = await LoadPublicAsync();
        var posts = published.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(category))
            posts = posts.Where(p => p.CategorySlug.Equals(category.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(tag))
            posts = posts.Where(p => p.Tags.Any(t => t.Equals(tag.Trim(), StringComparison.OrdinalIgnoreCase)));
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            posts = posts.Where(p =>
                p.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Excerpt.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.AuthorName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return new BlogListPage(posts.Select(p => p.Card).ToList(), sidebar);
    }

    public async Task<BlogArticlePage?> PublicArticleAsync(string slug)
    {
        var (published, sidebar) = await LoadPublicAsync();
        var post = published.FirstOrDefault(p => p.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));
        if (post is null)
            return null;

        var comments = await _blog.ListCommentsAsync(post.Id);
        var article = new BlogArticle(
            post.Id, post.Slug, post.Title, post.Excerpt, post.Body, post.AuthorName, post.PublishedAt,
            comments.Count, post.CategoryName, post.CategorySlug, post.Tags, post.HasCover,
            comments.Select(MapComment).ToList(), BlogBody.Read(post.Body), post.ShowAuthorPhoto);
        return new BlogArticlePage(article, sidebar);
    }

    public async Task<BlogCommentItem> AddCommentAsync(string slug, string author, string body)
    {
        var post = await _blog.GetBySlugAsync(slug);
        if (post is null || post.Status != BlogPost.PublishedStatus)
            throw new DomainException("Post is not published.", "Ese artículo no está publicado.");

        var comment = new BlogComment(post.Id, author, body);
        await _blog.AddCommentAsync(comment);
        await _blog.SaveAsync();
        return MapComment(comment);
    }

    public async Task<IReadOnlyList<AdminBlogPost>> AdminListAsync()
    {
        var posts = await _blog.ListPostsAsync();
        var categories = await CategoriesByIdAsync();
        var counts = await _blog.CommentCountsAsync();
        return posts.Select(p => MapAdmin(p, categories, counts)).ToList();
    }

    public async Task<AdminBlogDetail?> AdminGetAsync(int id)
    {
        var post = await _blog.GetPostAsync(id);
        if (post is null)
            return null;
        var categories = await CategoriesByIdAsync();
        var counts = await _blog.CommentCountsAsync();
        var comments = await _blog.ListCommentsAsync(id);
        return new AdminBlogDetail(MapAdmin(post, categories, counts), post.Body, comments.Select(MapComment).ToList());
    }

    public async Task<AdminBlogPost> CreateAsync(
        int categoryId, string title, string excerpt, string body, string authorName, string? tags,
        bool published, DateTime publishedAt, string? coverFileName, string? coverContentType,
        string? authorPhotoFileName, string? authorPhotoContentType, bool showAuthorPhoto)
    {
        if (await _blog.GetCategoryAsync(categoryId) is null)
            throw new DomainException("Category is missing.", "Esa categoría no existe.");

        var slug = await UniqueSlugAsync(BlogText.Slugify(title), null);
        var post = new BlogPost(
            categoryId, title, slug, excerpt, BlogBody.Canonical(body), authorName, BlogText.NormalizeTags(tags),
            published, publishedAt, coverFileName, coverContentType);
        post.SetShowAuthor(showAuthorPhoto);
        if (!string.IsNullOrWhiteSpace(authorPhotoFileName))
            post.SetAuthorPhoto(authorPhotoFileName, authorPhotoContentType ?? "image/jpeg");
        await _blog.AddPostAsync(post);
        await _blog.SaveAsync();
        var categories = await CategoriesByIdAsync();
        return MapAdmin(post, categories, new Dictionary<int, int>());
    }

    public async Task<AdminBlogPost?> UpdateAsync(
        int id, int categoryId, string title, string excerpt, string body, string authorName, string? tags,
        bool published, DateTime publishedAt, string? coverFileName, string? coverContentType, bool removeCover,
        string? authorPhotoFileName, string? authorPhotoContentType, bool showAuthorPhoto, bool removeAuthorPhoto)
    {
        var post = await _blog.GetPostAsync(id);
        if (post is null)
            return null;
        if (await _blog.GetCategoryAsync(categoryId) is null)
            throw new DomainException("Category is missing.", "Esa categoría no existe.");

        post.Edit(categoryId, title, excerpt, BlogBody.Canonical(body), authorName, BlogText.NormalizeTags(tags), published, publishedAt);
        if (!string.IsNullOrWhiteSpace(coverFileName))
            post.SetCover(coverFileName, coverContentType ?? "image/jpeg");
        else if (removeCover)
            post.ClearCover();

        post.SetShowAuthor(showAuthorPhoto);
        if (!string.IsNullOrWhiteSpace(authorPhotoFileName))
            post.SetAuthorPhoto(authorPhotoFileName, authorPhotoContentType ?? "image/jpeg");
        else if (removeAuthorPhoto)
            post.ClearAuthorPhoto();

        await _blog.SaveAsync();
        var categories = await CategoriesByIdAsync();
        var counts = await _blog.CommentCountsAsync();
        return MapAdmin(post, categories, counts);
    }

    public async Task<string?> DeletePostAsync(int id)
    {
        var post = await _blog.GetPostAsync(id);
        if (post is null)
            return null;
        var cover = post.CoverFileName;
        await _blog.DeletePostAsync(post);
        await _blog.SaveAsync();
        return cover ?? string.Empty;
    }

    public async Task<bool> PublishedImageAsync(string name)
    {
        if (!BlogBody.IsImageName(name))
            return false;
        name = name.ToLowerInvariant();
        var posts = await _blog.ListPostsAsync();
        return posts.Any(post =>
            post.Status == BlogPost.PublishedStatus &&
            post.Body.Contains(name, StringComparison.Ordinal));
    }

    public async Task<IReadOnlyList<string>> ImageNamesAsync(int id)
    {
        var post = await _blog.GetPostAsync(id);
        return post is null ? Array.Empty<string>() : BlogBody.ImageNames(post.Body);
    }

    public async Task<IReadOnlyList<string>> UnusedImagesAsync(IEnumerable<string> names, int? exceptId)
    {
        var posts = await _blog.ListPostsAsync();
        return names
            .Where(BlogBody.IsImageName)
            .Distinct(StringComparer.Ordinal)
            .Where(name => !posts.Any(post => post.Id != exceptId && post.Body.Contains(name, StringComparison.Ordinal)))
            .ToList();
    }

    public async Task<BlogCover?> CoverAsync(int id, bool publishedOnly)
    {
        var post = await _blog.GetPostAsync(id);
        if (post is null)
            return null;
        var published = post.Status == BlogPost.PublishedStatus;
        if (publishedOnly && !published)
            return null;
        if (!string.IsNullOrWhiteSpace(post.CoverFileName))
            return new BlogCover(post.CoverFileName, post.CoverContentType ?? "image/jpeg", published, false);

        var inline = BlogBody.ImageNames(post.Body).FirstOrDefault();
        if (inline is null)
            return null;
        var type = inline.EndsWith(".webp", StringComparison.Ordinal) ? "image/webp" : "image/jpeg";
        return new BlogCover(inline, type, published, true);
    }

    public async Task<BlogStoredFile?> AuthorPhotoAsync(int id, bool publicOnly)
    {
        var post = await _blog.GetPostAsync(id);
        if (post is null || string.IsNullOrWhiteSpace(post.AuthorPhotoFileName))
            return null;
        var published = post.Status == BlogPost.PublishedStatus;
        if (publicOnly && (!published || !post.ShowAuthorPhoto))
            return null;
        return new BlogStoredFile(
            post.AuthorPhotoFileName,
            post.AuthorPhotoContentType ?? "image/jpeg",
            publicOnly && published);
    }

    public async Task<IReadOnlyList<BlogCategoryItem>> CategoriesAsync()
    {
        var categories = await _blog.ListCategoriesAsync();
        var posts = await _blog.ListPostsAsync();
        return categories.Select(c => new BlogCategoryItem(
            c.Id, c.Name, c.Slug, posts.Count(p => p.CategoryId == c.Id && p.Status == BlogPost.PublishedStatus))).ToList();
    }

    public async Task<BlogCategoryItem> AddCategoryAsync(string name)
    {
        var slug = BlogText.Slugify(name);
        if (string.IsNullOrWhiteSpace(slug))
            throw new DomainException("Category slug is invalid.", "Ese nombre no sirve para el enlace.");
        if (await _blog.CategorySlugTakenAsync(slug))
            throw new DomainException("Category exists.", "Ya hay una categoría con ese nombre.");

        var category = new BlogCategory(name, slug);
        await _blog.AddCategoryAsync(category);
        await _blog.SaveAsync();
        return new BlogCategoryItem(category.Id, category.Name, category.Slug, 0);
    }

    public async Task<bool> DeleteCategoryAsync(int id)
    {
        var category = await _blog.GetCategoryAsync(id);
        if (category is null)
            return false;
        if (await _blog.CountPostsAsync(id) > 0)
            throw new DomainException("Category has posts.", "Esa categoría tiene artículos. Muévelos antes de borrarla.");
        await _blog.DeleteCategoryAsync(category);
        await _blog.SaveAsync();
        return true;
    }

    public async Task<string> AboutAsync()
    {
        var setting = await _blog.GetSettingAsync();
        return setting?.About ?? string.Empty;
    }

    public async Task<string> SaveAboutAsync(string about)
    {
        var setting = await _blog.GetSettingAsync();
        if (setting is null)
        {
            setting = new BlogSetting(about);
            await _blog.AddSettingAsync(setting);
        }
        else
        {
            setting.Update(about);
        }

        await _blog.SaveAsync();
        return setting.About;
    }

    public async Task<bool> DeleteCommentAsync(int id)
    {
        var comment = await _blog.GetCommentAsync(id);
        if (comment is null)
            return false;
        await _blog.DeleteCommentAsync(comment);
        await _blog.SaveAsync();
        return true;
    }

    private async Task<(List<PublicRow> Published, BlogSidebar Sidebar)> LoadPublicAsync()
    {
        var posts = await _blog.ListPostsAsync();
        var categories = await _blog.ListCategoriesAsync();
        var byId = categories.ToDictionary(c => c.Id);
        var counts = await _blog.CommentCountsAsync();
        var about = await AboutAsync();

        var published = posts
            .Where(p => p.Status == BlogPost.PublishedStatus)
            .Select(p =>
            {
                byId.TryGetValue(p.CategoryId, out var category);
                var tags = BlogText.SplitTags(p.Tags);
                var hasPhoto = !string.IsNullOrWhiteSpace(p.CoverFileName) || BlogBody.ImageNames(p.Body).Count > 0;
                var card = new BlogCard(
                    p.Id, p.Slug, p.Title, p.Excerpt, p.AuthorName, p.PublishedAt,
                    counts.GetValueOrDefault(p.Id),
                    category?.Name ?? "",
                    category?.Slug ?? "",
                    hasPhoto);
                var showAuthor = p.ShowAuthorPhoto && !string.IsNullOrWhiteSpace(p.AuthorPhotoFileName);
                return new PublicRow(p.Id, p.Slug, p.Title, p.Excerpt, p.Body, p.AuthorName, p.PublishedAt,
                    category?.Name ?? "", category?.Slug ?? "", tags, card.HasCover, card, showAuthor);
            })
            .ToList();

        var categoryItems = categories
            .Select(c => new BlogCategoryItem(c.Id, c.Name, c.Slug, published.Count(p => p.CategorySlug == c.Slug)))
            .ToList();
        var tags = published.SelectMany(p => p.Tags).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(t => t).ToList();
        var recent = published.Take(4).Select(p => p.Card).ToList();
        return (published, new BlogSidebar(categoryItems, recent, tags, about));
    }

    private async Task<string> UniqueSlugAsync(string baseSlug, int? exceptId)
    {
        if (string.IsNullOrWhiteSpace(baseSlug))
            throw new DomainException("Slug is invalid.", "El título necesita letras o números.");

        var slug = baseSlug;
        var n = 2;
        while (await _blog.SlugTakenAsync(slug, exceptId))
        {
            slug = $"{baseSlug}-{n}";
            n++;
            if (n > 50)
                throw new DomainException("Slug is taken.", "Ese título ya está en uso.");
        }

        return slug;
    }

    private async Task<Dictionary<int, BlogCategory>> CategoriesByIdAsync() =>
        (await _blog.ListCategoriesAsync()).ToDictionary(c => c.Id);

    private static AdminBlogPost MapAdmin(BlogPost post, IReadOnlyDictionary<int, BlogCategory> categories, IReadOnlyDictionary<int, int> counts)
    {
        categories.TryGetValue(post.CategoryId, out var category);
        return new AdminBlogPost(
            post.Id, post.Title, post.Slug, post.Excerpt, post.AuthorName, post.Tags, post.Status, post.PublishedAt,
            post.CategoryId, category?.Name ?? "", counts.GetValueOrDefault(post.Id),
            !string.IsNullOrWhiteSpace(post.CoverFileName),
            !string.IsNullOrWhiteSpace(post.AuthorPhotoFileName),
            post.ShowAuthorPhoto);
    }

    private static BlogCommentItem MapComment(BlogComment comment) =>
        new(comment.Id, comment.AuthorName, comment.Body, comment.CreatedAt);

    private sealed record PublicRow(
        int Id, string Slug, string Title, string Excerpt, string Body, string AuthorName, DateTime PublishedAt,
        string CategoryName, string CategorySlug, IReadOnlyList<string> Tags, bool HasCover, BlogCard Card,
        bool ShowAuthorPhoto);
}

public static class BlogText
{
    public static string Slugify(string value)
    {
        var form = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in form)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;
            if (char.IsLetterOrDigit(c))
                sb.Append(c);
            else if (sb.Length > 0 && sb[^1] != '-')
                sb.Append('-');
        }

        return sb.ToString().Trim('-');
    }

    public static string NormalizeTags(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var parts = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.ToLowerInvariant())
            .Where(p => p.Length > 0 && p.Length <= 40)
            .Distinct()
            .Take(12);
        return string.Join(", ", parts);
    }

    public static IReadOnlyList<string> SplitTags(string tags) =>
        tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

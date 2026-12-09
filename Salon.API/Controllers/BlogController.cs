using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.API.Blog;
using Salon.API.Looks;
using Salon.API.Security;
using Salon.Application.UseCases.Blog;
using Salon.Domain.Common;

namespace Salon.API.Controllers;

[ApiController]
[Route("api/blog")]
public class BlogController : ControllerBase
{
    private readonly BlogService _blog;
    private readonly PublicActionQuota _quota;
    private readonly IWebHostEnvironment _environment;

    public BlogController(BlogService blog, PublicActionQuota quota, IWebHostEnvironment environment)
    {
        _blog = blog;
        _quota = quota;
        _environment = environment;
    }

    [HttpGet("public")]
    [AllowAnonymous]
    public async Task<IActionResult> PublicList([FromQuery] string? q, [FromQuery] string? category, [FromQuery] string? tag) =>
        Ok(await _blog.PublicListAsync(q, category, tag));

    [HttpGet("public/{slug}")]
    [AllowAnonymous]
    public async Task<IActionResult> PublicArticle(string slug)
    {
        var page = await _blog.PublicArticleAsync(slug);
        return page is null ? NotFound(new { error = "Ese artículo no está publicado." }) : Ok(page);
    }

    [HttpGet("public/{id:int}/cover")]
    [AllowAnonymous]
    public async Task<IActionResult> PublicCover(int id) => await CoverFile(id, publishedOnly: true);

    [HttpGet("public/images/{name}")]
    [AllowAnonymous]
    public async Task<IActionResult> PublicImage(string name)
    {
        if (!await _blog.PublishedImageAsync(name))
            return NotFound();
        return ImageFile(name, cache: true);
    }

    [HttpPost("images")]
    [Authorize]
    [RequirePermission("blogs.crear", "blogs.editar")]
    public async Task<IActionResult> UploadImage(IFormFile? file)
    {
        var stored = await StoreImageAsync(file);
        return Ok(new { fileName = stored.FileName });
    }

    [HttpGet("images/{name}")]
    [Authorize]
    [RequirePermission("blogs.ver")]
    public IActionResult Image(string name)
    {
        if (!BlogBody.IsImageName(name))
            return NotFound();
        return ImageFile(name, cache: false);
    }

    [HttpPost("public/{slug}/comments")]
    [AllowAnonymous]
    public async Task<IActionResult> Comment(string slug, [FromBody] BlogCommentForm form)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_quota.TryConsume("blog-comment", ip, 6, TimeSpan.FromHours(1)))
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Has enviado varios comentarios. Espera un poco." });

        var comment = await _blog.AddCommentAsync(slug, form.AuthorName, form.Body);
        return Ok(comment);
    }

    [HttpGet("posts")]
    [Authorize]
    [RequirePermission("blogs.ver")]
    public async Task<IActionResult> List() => Ok(await _blog.AdminListAsync());

    [HttpGet("posts/{id:int}")]
    [Authorize]
    [RequirePermission("blogs.ver")]
    public async Task<IActionResult> Get(int id)
    {
        var post = await _blog.AdminGetAsync(id);
        return post is null ? NotFound(new { error = "Ese artículo no existe." }) : Ok(post);
    }

    [HttpGet("posts/{id:int}/cover")]
    [Authorize]
    [RequirePermission("blogs.ver")]
    public Task<IActionResult> Cover(int id) => CoverFile(id, publishedOnly: false);

    [HttpGet("public/{id:int}/author")]
    [AllowAnonymous]
    public Task<IActionResult> PublicAuthor(int id) => AuthorFile(id, publicOnly: true);

    [HttpGet("posts/{id:int}/author")]
    [Authorize]
    [RequirePermission("blogs.ver")]
    public Task<IActionResult> Author(int id) => AuthorFile(id, publicOnly: false);

    [HttpPost("posts")]
    [Authorize]
    [RequirePermission("blogs.crear")]
    public async Task<IActionResult> Create([FromForm] BlogPostForm form)
    {
        var canonical = BlogBody.Canonical(form.Body);
        EnsureImages(canonical);
        var written = await StoreCoverAsync(form.Cover);
        var author = await StoreAuthorAsync(form.AuthorPhoto);
        try
        {
            var post = await _blog.CreateAsync(
                form.CategoryId, form.Title, form.Excerpt, canonical, form.AuthorName, form.Tags,
                form.Published, ParseDate(form.PublishedAt), written?.FileName, written?.ContentType,
                author?.FileName, author?.ContentType, form.ShowAuthorPhoto);
            return Ok(post);
        }
        catch
        {
            DeleteCover(written?.FileName);
            DeleteAuthor(author?.FileName);
            throw;
        }
    }

    [HttpPut("posts/{id:int}")]
    [Authorize]
    [RequirePermission("blogs.editar")]
    public async Task<IActionResult> Update(int id, [FromForm] BlogPostForm form)
    {
        var previousImages = await _blog.ImageNamesAsync(id);
        var canonical = BlogBody.Canonical(form.Body);
        EnsureImages(canonical);
        var previous = await _blog.CoverAsync(id, publishedOnly: false);
        var previousAuthor = await _blog.AuthorPhotoAsync(id, publicOnly: false);
        var written = await StoreCoverAsync(form.Cover);
        var author = await StoreAuthorAsync(form.AuthorPhoto);
        try
        {
            var post = await _blog.UpdateAsync(
                id, form.CategoryId, form.Title, form.Excerpt, canonical, form.AuthorName, form.Tags,
                form.Published, ParseDate(form.PublishedAt), written?.FileName, written?.ContentType, form.RemoveCover,
                author?.FileName, author?.ContentType, form.ShowAuthorPhoto, form.RemoveAuthorPhoto);
            if (post is null)
            {
                DeleteCover(written?.FileName);
                DeleteAuthor(author?.FileName);
                return NotFound(new { error = "Ese artículo no existe." });
            }

            if (previous is not null && !previous.Inline && (written is not null || form.RemoveCover))
                DeleteCover(previous.FileName);
            if (previousAuthor is not null && (author is not null || form.RemoveAuthorPhoto))
                DeleteAuthor(previousAuthor.FileName);
            await DeleteImages(previousImages.Except(BlogBody.ImageNames(canonical)), id);
            return Ok(post);
        }
        catch
        {
            DeleteCover(written?.FileName);
            DeleteAuthor(author?.FileName);
            throw;
        }
    }

    [HttpDelete("posts/{id:int}")]
    [Authorize]
    [RequirePermission("blogs.eliminar")]
    public async Task<IActionResult> Delete(int id)
    {
        var images = await _blog.ImageNamesAsync(id);
        var author = await _blog.AuthorPhotoAsync(id, publicOnly: false);
        var cover = await _blog.DeletePostAsync(id);
        if (cover is null)
            return NotFound(new { error = "Ese artículo no existe." });
        DeleteCover(cover);
        DeleteAuthor(author?.FileName);
        await DeleteImages(images, null);
        return NoContent();
    }

    [HttpGet("categories")]
    [Authorize]
    [RequirePermission("blogs.ver")]
    public async Task<IActionResult> Categories() => Ok(await _blog.CategoriesAsync());

    [HttpPost("categories")]
    [Authorize]
    [RequirePermission("blogs.crear")]
    public async Task<IActionResult> AddCategory([FromBody] BlogCategoryForm form) =>
        Ok(await _blog.AddCategoryAsync(form.Name));

    [HttpDelete("categories/{id:int}")]
    [Authorize]
    [RequirePermission("blogs.eliminar")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var removed = await _blog.DeleteCategoryAsync(id);
        return removed ? NoContent() : NotFound(new { error = "Esa categoría no existe." });
    }

    [HttpGet("about")]
    [Authorize]
    [RequirePermission("blogs.ver")]
    public async Task<IActionResult> About() => Ok(new { about = await _blog.AboutAsync() });

    [HttpPut("about")]
    [Authorize]
    [RequirePermission("blogs.editar")]
    public async Task<IActionResult> SaveAbout([FromBody] BlogAboutForm form) =>
        Ok(new { about = await _blog.SaveAboutAsync(form.About) });

    [HttpDelete("comments/{id:int}")]
    [Authorize]
    [RequirePermission("blogs.eliminar")]
    public async Task<IActionResult> DeleteComment(int id)
    {
        var removed = await _blog.DeleteCommentAsync(id);
        return removed ? NoContent() : NotFound(new { error = "Ese comentario no existe." });
    }

    private async Task<IActionResult> CoverFile(int id, bool publishedOnly)
    {
        var cover = await _blog.CoverAsync(id, publishedOnly);
        if (cover is null)
            return NotFound();

        var path = cover.Inline
            ? BlogImageFiles.PathFor(_environment.ContentRootPath, cover.FileName)
            : BlogCoverFiles.PathFor(_environment.ContentRootPath, cover.FileName);
        if (!System.IO.File.Exists(path))
            return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = cover.Published ? "public, max-age=86400" : "no-store";
        Response.Headers["Content-Disposition"] = "inline";
        return PhysicalFile(path, cover.ContentType);
    }

    private async Task<IActionResult> AuthorFile(int id, bool publicOnly)
    {
        var photo = await _blog.AuthorPhotoAsync(id, publicOnly);
        if (photo is null)
            return NotFound();

        var path = BlogAuthorFiles.PathFor(_environment.ContentRootPath, photo.FileName);
        if (!System.IO.File.Exists(path))
            return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = photo.CachePublic ? "public, max-age=86400" : "no-store";
        Response.Headers["Content-Disposition"] = "inline";
        return PhysicalFile(path, photo.ContentType);
    }

    private IActionResult ImageFile(string name, bool cache)
    {
        var path = BlogImageFiles.PathFor(_environment.ContentRootPath, name.ToLowerInvariant());
        if (!System.IO.File.Exists(path))
            return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = cache ? "public, max-age=86400" : "no-store";
        Response.Headers["Content-Disposition"] = "inline";
        var type = name.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) ? "image/webp" : "image/jpeg";
        return PhysicalFile(path, type);
    }

    private async Task<StoredCover> StoreImageAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            throw new DomainException("Image is required.", "Adjunta una imagen.");
        return await WriteImageAsync(file);
    }

    private async Task<StoredCover?> StoreCoverAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return null;
        return await WriteImageAsync(file, BlogCoverFiles.DirectoryFor(_environment.ContentRootPath));
    }

    private async Task<StoredCover?> StoreAuthorAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return null;
        return await WriteImageAsync(file, BlogAuthorFiles.DirectoryFor(_environment.ContentRootPath));
    }

    private async Task<StoredCover> WriteImageAsync(IFormFile file, string? directory = null)
    {
        if (file.Length > 8 * 1024 * 1024)
            throw new DomainException("Image is too large.", "La imagen no puede superar 8 MB.");

        await using var stream = file.OpenReadStream();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        var (bytes, extension, contentType) = LookImageNormalizer.Normalize(buffer.ToArray());
        var name = $"{Guid.NewGuid():N}{extension}";
        directory ??= BlogImageFiles.DirectoryFor(_environment.ContentRootPath);
        Directory.CreateDirectory(directory);
        await System.IO.File.WriteAllBytesAsync(Path.Combine(directory, name), bytes);
        return new StoredCover(name, contentType);
    }

    private void EnsureImages(string canonical)
    {
        foreach (var name in BlogBody.ImageNames(canonical))
        {
            var path = BlogImageFiles.PathFor(_environment.ContentRootPath, name);
            if (!System.IO.File.Exists(path))
                throw new DomainException("Image is missing.", "Una de las fotos ya no está. Vuelve a subirla.");
        }
    }

    private async Task DeleteImages(IEnumerable<string> names, int? exceptId)
    {
        foreach (var name in await _blog.UnusedImagesAsync(names, exceptId))
        {
            var path = BlogImageFiles.PathFor(_environment.ContentRootPath, name);
            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }
    }

    private void DeleteCover(string? fileName) => DeleteStored(BlogCoverFiles.DirectoryFor(_environment.ContentRootPath), fileName);

    private void DeleteAuthor(string? fileName) => DeleteStored(BlogAuthorFiles.DirectoryFor(_environment.ContentRootPath), fileName);

    private static void DeleteStored(string directory, string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return;
        var path = Path.Combine(directory, fileName);
        if (System.IO.File.Exists(path))
            System.IO.File.Delete(path);
    }

    private static DateTime ParseDate(string? value)
    {
        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
            return parsed;
        return DateTime.UtcNow;
    }

    private sealed record StoredCover(string FileName, string ContentType);

    public class BlogPostForm
    {
        public string Title { get; set; } = string.Empty;
        public string Excerpt { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string AuthorName { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string? Tags { get; set; }
        public string? PublishedAt { get; set; }
        public bool Published { get; set; }
        public bool RemoveCover { get; set; }
        public IFormFile? Cover { get; set; }
        public bool ShowAuthorPhoto { get; set; }
        public bool RemoveAuthorPhoto { get; set; }
        public IFormFile? AuthorPhoto { get; set; }
    }

    public class BlogCategoryForm
    {
        public string Name { get; set; } = string.Empty;
    }

    public class BlogAboutForm
    {
        public string About { get; set; } = string.Empty;
    }

    public class BlogCommentForm
    {
        public string AuthorName { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
    }
}

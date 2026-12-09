namespace Salon.API.Blog;

public static class BlogImageFiles
{
    public static string DirectoryFor(string contentRoot) =>
        Path.Combine(contentRoot, "App_Data", "blog-images");

    public static string PathFor(string contentRoot, string storedFileName) =>
        Path.Combine(DirectoryFor(contentRoot), storedFileName);
}

public static class BlogAuthorFiles
{
    public static string DirectoryFor(string contentRoot) =>
        Path.Combine(contentRoot, "App_Data", "blog-authors");

    public static string PathFor(string contentRoot, string storedFileName) =>
        Path.Combine(DirectoryFor(contentRoot), storedFileName);
}

public static class BlogCoverFiles
{
    public static string DirectoryFor(string contentRoot) =>
        Path.Combine(contentRoot, "App_Data", "blog-covers");

    public static string PathFor(string contentRoot, string storedFileName) =>
        Path.Combine(DirectoryFor(contentRoot), storedFileName);
}

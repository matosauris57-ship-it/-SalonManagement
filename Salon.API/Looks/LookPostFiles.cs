namespace Salon.API.Looks;

public static class LookPostFiles
{
    public static string DirectoryFor(string contentRoot) =>
        Path.Combine(contentRoot, "App_Data", "look-posts");

    public static string PathFor(string contentRoot, string storedFileName) =>
        Path.Combine(DirectoryFor(contentRoot), storedFileName);
}

public class SubmitLookPostForm
{
    public string AuthorName { get; set; } = string.Empty;
    public string Caption { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Code { get; set; }
    public IFormFile? File { get; set; }
}

using System.Text.RegularExpressions;

namespace Salon.API.Rewards;

public static class RewardImageFiles
{
    private static readonly Regex Name = new("^[a-f0-9]{32}\\.(jpg|webp)$", RegexOptions.Compiled);

    public static string Directory(IWebHostEnvironment env)
    {
        var dir = Path.Combine(env.ContentRootPath, "App_Data", "reward-images");
        System.IO.Directory.CreateDirectory(dir);
        return dir;
    }

    public static string? SafePath(IWebHostEnvironment env, string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || !Name.IsMatch(name))
            return null;

        var path = Path.Combine(Directory(env), name);
        var full = Path.GetFullPath(path);
        var root = Path.GetFullPath(Directory(env));
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(full))
            return null;

        return full;
    }

    public static void Delete(IWebHostEnvironment env, string? name)
    {
        var path = SafePath(env, name);
        if (path is null)
            return;

        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
    }
}

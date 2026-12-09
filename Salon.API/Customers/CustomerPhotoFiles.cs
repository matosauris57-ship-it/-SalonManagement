namespace Salon.API.Customers;

public static class CustomerPhotoFiles
{
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".gif"] = "image/gif"
    };

    public const long MaxBytes = 8 * 1024 * 1024;

    public static bool TryContentType(string extension, out string contentType) =>
        ContentTypes.TryGetValue(extension, out contentType!);

    public static string DirectoryFor(string contentRoot, int customerId) =>
        Path.Combine(contentRoot, "App_Data", "customer-photos", customerId.ToString());

    public static string PathFor(string contentRoot, int customerId, string storedFileName) =>
        Path.Combine(DirectoryFor(contentRoot, customerId), storedFileName);

    public static bool LooksLikeImage(byte[] data, string extension)
    {
        if (data.Length < 12) return false;
        return extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF,
            ".png" => data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47,
            ".gif" => data[0] == 0x47 && data[1] == 0x49 && data[2] == 0x46,
            ".webp" => data[0] == 0x52 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x46
                       && data[8] == 0x57 && data[9] == 0x45 && data[10] == 0x42 && data[11] == 0x50,
            _ => false
        };
    }
}

public class AddCustomerPhotoForm
{
    public string Caption { get; set; } = string.Empty;
    public DateTime TakenOn { get; set; }
    public IFormFile? File { get; set; }
}

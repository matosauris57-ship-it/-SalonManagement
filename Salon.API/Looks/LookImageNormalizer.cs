using Salon.Domain.Common;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace Salon.API.Looks;

/// <summary>
/// Decodes the upload and writes a new JPEG or WebP without EXIF, GPS or other metadata.
/// GIF and anything that does not decode as a real image are rejected.
/// </summary>
public static class LookImageNormalizer
{
    public const int MaxEdge = 2048;
    public const long MaxPixels = 24_000_000;

    public static (byte[] Bytes, string Extension, string ContentType) Normalize(byte[] input)
    {
        IImageFormat? format;
        try
        {
            format = Image.DetectFormat(input);
        }
        catch
        {
            format = null;
        }

        if (format is null || format.Name is not ("JPEG" or "PNG" or "WEBP"))
            throw new DomainException("Unsupported image.", "Usa una imagen JPG, PNG o WEBP.");

        ImageInfo info;
        try
        {
            info = Image.Identify(input);
        }
        catch (DomainException)
        {
            throw;
        }
        catch
        {
            throw new DomainException("Invalid image.", "El archivo no es una imagen válida.");
        }

        if (info.Width < 1 || info.Height < 1
            || info.Width > 8000 || info.Height > 8000
            || (long)info.Width * info.Height > MaxPixels)
            throw new DomainException("Image is too large.", "La imagen es demasiado grande.");

        using var image = Load(input);
        image.Mutate(ctx => ctx.AutoOrient());
        image.Metadata.ExifProfile = null;
        image.Metadata.IccProfile = null;
        image.Metadata.XmpProfile = null;

        if (image.Width > MaxEdge || image.Height > MaxEdge)
        {
            image.Mutate(ctx => ctx.Resize(new ResizeOptions
            {
                Size = new Size(MaxEdge, MaxEdge),
                Mode = ResizeMode.Max
            }));
        }

        using var output = new MemoryStream();
        if (format.Name == "WEBP")
        {
            image.SaveAsWebp(output, new WebpEncoder { Quality = 82, FileFormat = WebpFileFormatType.Lossy });
            return Fit(output.ToArray(), ".webp", "image/webp", image);
        }

        image.SaveAsJpeg(output, new JpegEncoder { Quality = 85 });
        var jpeg = output.ToArray();
        if (jpeg.Length > Salon.API.Customers.CustomerPhotoFiles.MaxBytes)
            throw new DomainException("Image is too large.", "La imagen no puede superar 8 MB.");
        return (jpeg, ".jpg", "image/jpeg");
    }

    private static Image Load(byte[] input)
    {
        try
        {
            return Image.Load(input);
        }
        catch
        {
            throw new DomainException("Invalid image.", "El archivo no es una imagen válida.");
        }
    }

    private static (byte[] Bytes, string Extension, string ContentType) Fit(byte[] bytes, string extension, string contentType, Image image)
    {
        if (bytes.Length <= CustomerPhotoFilesMax())
            return (bytes, extension, contentType);

        using var smaller = new MemoryStream();
        image.SaveAsJpeg(smaller, new JpegEncoder { Quality = 60 });
        if (smaller.Length > CustomerPhotoFilesMax())
            throw new DomainException("Image is too large.", "La imagen no puede superar 8 MB.");
        return (smaller.ToArray(), ".jpg", "image/jpeg");
    }

    private static long CustomerPhotoFilesMax() => Salon.API.Customers.CustomerPhotoFiles.MaxBytes;
}

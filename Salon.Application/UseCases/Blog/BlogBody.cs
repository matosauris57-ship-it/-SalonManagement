using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Salon.Domain.Common;

namespace Salon.Application.UseCases.Blog;

public sealed record BlogContentBlock(string Type, string Text, string File);

/// <summary>
/// Article body as ordered parts: text, a heading, or a photo. Stored as JSON.
/// Older articles that are plain text still open as text parts.
/// </summary>
public static class BlogBody
{
    public const int MaxLength = 40000;
    private static readonly Regex ImageName = new(
        "^[a-f0-9]{32}\\.(jpg|webp)$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static bool IsImageName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && ImageName.IsMatch(name);

    public static string Canonical(string? raw)
    {
        var blocks = Read(raw, strict: true);
        if (blocks.Count == 0)
            throw new DomainException("Body is required.", "Escribe el artículo o añade una foto.");

        var json = JsonSerializer.Serialize(blocks.Select(block => new Wire
        {
            Type = block.Type,
            Text = string.IsNullOrEmpty(block.Text) ? null : block.Text,
            File = block.Type == "image" ? block.File : null
        }), Json);

        if (json.Length > MaxLength)
            throw new DomainException("Body is too long.", "El artículo es demasiado largo.");
        return json;
    }

    public static IReadOnlyList<string> ImageNames(string? raw) =>
        Read(raw, strict: false).Where(block => block.Type == "image").Select(block => block.File).ToList();

    public static IReadOnlyList<BlogContentBlock> Read(string? raw) => Read(raw, strict: false);

    private static IReadOnlyList<BlogContentBlock> Read(string? raw, bool strict)
    {
        var text = (raw ?? string.Empty).Trim();
        if (text.Length == 0)
            return Array.Empty<BlogContentBlock>();

        if (text.StartsWith('['))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<List<Wire>>(text, Json) ?? new List<Wire>();
                return Normalize(parsed);
            }
            catch (JsonException) when (!strict)
            {
            }
            catch (JsonException)
            {
                throw new DomainException("Body is invalid.", "El artículo no se pudo leer. Vuelve a guardarlo.");
            }
        }

        return text.Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(part => part.Length > 0)
            .Take(40)
            .Select(part => new BlogContentBlock("text", part.Length > 8000 ? part[..8000] : part, ""))
            .ToList();
    }

    private static IReadOnlyList<BlogContentBlock> Normalize(List<Wire> parsed)
    {
        if (parsed.Count > 40)
            throw new DomainException("Too many blocks.", "El artículo no puede tener más de 40 partes.");

        var blocks = new List<BlogContentBlock>();
        foreach (var item in parsed)
        {
            var type = (item.Type ?? string.Empty).Trim().ToLowerInvariant();
            if (type is "heading" or "text")
            {
                var value = (item.Text ?? string.Empty).Trim();
                if (value.Length == 0)
                    continue;
                var max = type == "heading" ? 160 : 8000;
                if (value.Length > max)
                    throw new DomainException(
                        "Block is too long.",
                        type == "heading"
                            ? "Un título no puede superar 160 caracteres."
                            : "Un texto no puede superar 8 000 caracteres.");
                blocks.Add(new BlogContentBlock(type, value, ""));
            }
            else if (type == "image")
            {
                var file = (item.File ?? string.Empty).Trim().ToLowerInvariant();
                if (!IsImageName(file))
                    throw new DomainException("Image name is invalid.", "Una de las fotos no es válida. Vuelve a subirla.");
                var alt = (item.Text ?? string.Empty).Trim();
                if (alt.Length > 160)
                    throw new DomainException("Alt is too long.", "El texto de la foto no puede superar 160 caracteres.");
                blocks.Add(new BlogContentBlock("image", alt, file));
            }
            else if (type.Length > 0)
            {
                throw new DomainException("Block type is invalid.", "Hay una parte del artículo que no se reconoce.");
            }
        }

        return blocks;
    }

    private sealed class Wire
    {
        public string? Type { get; set; }
        public string? Text { get; set; }
        public string? File { get; set; }
    }
}

using System.Text.RegularExpressions;

namespace Salon.Application.Email;

public static class EmailTemplateRenderer
{
    private static readonly Regex Token = new(@"\{\{\s*([a-zA-Z]+)\s*\}\}", RegexOptions.Compiled);

    public static string Apply(string template, IReadOnlyDictionary<string, string> values)
    {
        if (string.IsNullOrEmpty(template))
            return "";

        return Token.Replace(template, match =>
        {
            var key = match.Groups[1].Value.ToLowerInvariant();
            return values.TryGetValue(key, out var value) ? value : match.Value;
        });
    }
}

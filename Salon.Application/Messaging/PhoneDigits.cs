namespace Salon.Application.Messaging;

public static class PhoneDigits
{
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        Span<char> buffer = stackalloc char[value.Length];
        var n = 0;
        foreach (var ch in value)
        {
            if (char.IsDigit(ch))
                buffer[n++] = ch;
        }
        return new string(buffer[..n]);
    }

    public static bool IsPlausible(string digits) => digits.Length is >= 8 and <= 15;

    public static string Mask(string digits)
    {
        if (digits.Length <= 4)
            return "****";
        return new string('*', digits.Length - 4) + digits[^4..];
    }
}

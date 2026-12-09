using System.Security.Cryptography;
using System.Text;

namespace Salon.Application.Messaging;

public static class AccessCodeHasher
{
    public static string Hash(string pepper, string purpose, string phoneDigits, string code)
    {
        var key = Encoding.UTF8.GetBytes(string.IsNullOrWhiteSpace(pepper) ? "salon-dev-pepper" : pepper);
        using var hmac = new HMACSHA256(key);
        var data = Encoding.UTF8.GetBytes($"{purpose}|{phoneDigits}|{code}");
        return Convert.ToHexString(hmac.ComputeHash(data));
    }
}

public sealed class WhatsAppSettings
{
    public bool Enabled { get; set; }
    public string Token { get; set; } = "";
    public string PhoneNumberId { get; set; } = "";
    public string CodePepper { get; set; } = "";
}

public interface IWhatsAppSender
{
    Task SendCodeAsync(string phoneDigits, string code, CancellationToken cancellationToken = default);
}

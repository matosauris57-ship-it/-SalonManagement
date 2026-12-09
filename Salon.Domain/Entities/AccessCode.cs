using System.Security.Cryptography;
using System.Text;
using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// One-time code sent by WhatsApp. The code itself is never stored, only its hash.
/// </summary>
public class AccessCode
{
    public const string LoyaltyPurpose = "loyalty";
    public const string LookPurpose = "look";
    public const int MaxAttempts = 5;

    public int Id { get; private set; }
    public string Purpose { get; private set; } = string.Empty;
    public string PhoneDigits { get; private set; } = string.Empty;
    public string CodeHash { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTime? ConsumedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    protected AccessCode() { }

    public AccessCode(string purpose, string phoneDigits, string codeHash, DateTime expiresAt)
    {
        if (purpose is not (LoyaltyPurpose or LookPurpose))
            throw new DomainException("Unknown code purpose.");
        if (string.IsNullOrWhiteSpace(phoneDigits) || string.IsNullOrWhiteSpace(codeHash))
            throw new DomainException("Code is incomplete.");

        Purpose = purpose;
        PhoneDigits = phoneDigits;
        CodeHash = codeHash;
        ExpiresAt = expiresAt;
        CreatedAt = DateTime.UtcNow;
    }

    public void Invalidate() => ConsumedAt ??= DateTime.UtcNow;

    /// <summary>Counts the attempt. Returns true only when the hash matches and the code is still usable.</summary>
    public bool TryConsume(string codeHash, DateTime now)
    {
        if (ConsumedAt != null || now > ExpiresAt || Attempts >= MaxAttempts)
            return false;

        Attempts++;
        if (CodeHash.Length != codeHash.Length
            || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(CodeHash), Encoding.ASCII.GetBytes(codeHash)))
            return false;

        ConsumedAt = now;
        return true;
    }
}

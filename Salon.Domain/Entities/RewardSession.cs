namespace Salon.Domain.Entities;

/// <summary>
/// Short-lived proof that a WhatsApp code was valid. The raw token is never stored.
/// </summary>
public class RewardSession
{
    public int Id { get; private set; }
    public int CustomerId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    protected RewardSession() { }

    public RewardSession(int customerId, string tokenHash, DateTime expiresAt)
    {
        CustomerId = customerId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
        CreatedAt = DateTime.UtcNow;
    }

    public void Extend(DateTime expiresAt) => ExpiresAt = expiresAt;
}

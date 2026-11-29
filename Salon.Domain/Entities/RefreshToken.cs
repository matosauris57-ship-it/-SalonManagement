using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// Opaque refresh token used to obtain a new JWT access token without re-login.
/// </summary>
public class RefreshToken
{
    public int Id { get; private set; }
    public int UserId { get; private set; }
    public string Token { get; private set; } = default!;
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public string? ReplacedByToken { get; private set; }

    public bool IsActive => RevokedAtUtc is null && ExpiresAtUtc > DateTime.UtcNow;

    protected RefreshToken() { }

    public RefreshToken(int userId, string token, DateTime expiresAtUtc)
    {
        if (userId <= 0) throw new DomainException("User id is required.");
        if (string.IsNullOrWhiteSpace(token)) throw new DomainException("Token is required.");
        if (expiresAtUtc <= DateTime.UtcNow) throw new DomainException("Refresh token expiry must be in the future.");

        UserId = userId;
        Token = token;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void Revoke(string? replacedByToken = null)
    {
        RevokedAtUtc = DateTime.UtcNow;
        ReplacedByToken = replacedByToken;
    }
}

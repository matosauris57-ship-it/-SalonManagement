namespace Salon.Application.UseCases.Auth;

/// <summary>
/// Login response returned to the client.
/// </summary>
public class LoginResponse
{
    public string Token { get; set; } = default!;
    public string RefreshToken { get; set; } = default!;
    public string Role { get; set; } = default!;
    public string Email { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
    public DateTime RefreshTokenExpiresAt { get; set; }
    public bool MustChangePassword { get; set; }
    public IReadOnlyList<string> Permissions { get; set; } = [];
}

using Salon.Domain.Entities;

namespace Salon.Application.Security;

public record TokenPair(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAt,
    DateTime RefreshTokenExpiresAt,
    int UserId,
    string Email,
    string Role,
    bool MustChangePassword);

/// <summary>
/// Issues and validates JWT access tokens and refresh tokens.
/// Implementation lives in Infrastructure.
/// </summary>
public interface ITokenService
{
    TokenPair CreateTokenPair(User user);
    Task<TokenPair> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Salon.Application.Security;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Security;

public class JwtTokenService : ITokenService
{
    private readonly IConfiguration _config;
    private readonly SalonDbContext _db;

    public JwtTokenService(IConfiguration config, SalonDbContext db)
    {
        _config = config;
        _db = db;
    }

    public TokenPair CreateTokenPair(User user)
    {
        var accessMinutes = int.Parse(_config["Jwt:ExpiryMinutes"] ?? "30");
        var refreshDays = int.Parse(_config["Jwt:RefreshTokenDays"] ?? "7");
        var accessExpires = DateTime.UtcNow.AddMinutes(accessMinutes);
        var refreshExpires = DateTime.UtcNow.AddDays(refreshDays);

        var accessToken = CreateAccessToken(user, accessExpires);
        var refreshTokenValue = GenerateSecureToken();

        _db.RefreshTokens.Add(new RefreshToken(user.Id, refreshTokenValue, refreshExpires));
        _db.SaveChanges();

        return ToPair(accessToken, refreshTokenValue, accessExpires, refreshExpires, user);
    }

    public async Task<TokenPair> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var existing = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == refreshToken, cancellationToken)
            ?? throw new DomainException("Invalid refresh token.");

        if (!existing.IsActive)
            throw new DomainException("Refresh token is expired or revoked.");

        var user = await _db.DomainUsers.FirstOrDefaultAsync(u => u.Id == existing.UserId, cancellationToken)
            ?? throw new DomainException("User not found for refresh token.");

        if (user.Status == "Inactive")
            throw new DomainException("Your account has been deactivated.");

        var accessMinutes = int.Parse(_config["Jwt:ExpiryMinutes"] ?? "30");
        var refreshDays = int.Parse(_config["Jwt:RefreshTokenDays"] ?? "7");
        var accessExpires = DateTime.UtcNow.AddMinutes(accessMinutes);
        var refreshExpires = DateTime.UtcNow.AddDays(refreshDays);

        var newRefresh = GenerateSecureToken();
        existing.Revoke(newRefresh);
        _db.RefreshTokens.Add(new RefreshToken(user.Id, newRefresh, refreshExpires));

        var accessToken = CreateAccessToken(user, accessExpires);
        await _db.SaveChangesAsync(cancellationToken);

        return ToPair(accessToken, newRefresh, accessExpires, refreshExpires, user);
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var existing = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == refreshToken, cancellationToken);

        if (existing is null || !existing.IsActive)
            return;

        existing.Revoke();
        await _db.SaveChangesAsync(cancellationToken);
    }

    private string CreateAccessToken(User user, DateTime expiresAt)
    {
        var keyValue = _config["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is not configured. Set it via User Secrets or environment variables.");

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyValue));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static TokenPair ToPair(
        string access, string refresh, DateTime accessExp, DateTime refreshExp, User user)
        => new(access, refresh, accessExp, refreshExp, user.Id, user.Email, user.Role, user.MustChangePassword);

    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }
}

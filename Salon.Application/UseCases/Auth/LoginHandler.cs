using Salon.Application.Auth;
using Salon.Application.Security;
using Salon.Domain.Common;

namespace Salon.Application.UseCases.Auth;

/// <summary>
/// Validates login credentials and returns JWT + refresh token plus user context.
/// Invalid credentials are returned as <see cref="LoginResult.Failure"/> — not thrown.
/// </summary>
public class LoginHandler
{
    private readonly Domain.Interfaces.IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IRolePermissionStore _permissions;
    private readonly Domain.Interfaces.IStaffRepository _staff;

    public LoginHandler(
        Domain.Interfaces.IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IRolePermissionStore permissions,
        Domain.Interfaces.IStaffRepository staff)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _permissions = permissions;
        _staff = staff;
    }

    public async Task<LoginResult> Handle(LoginCommand command)
    {
        var email = command.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(command.Password))
            return LoginResult.Failure("Invalid credentials.");

        var user = await _userRepository.GetByEmailAsync(email);
        if (user is null)
            return LoginResult.Failure("Invalid credentials.");

        bool passwordValid;
        try
        {
            passwordValid = _passwordHasher.Verify(command.Password, user.PasswordHash);
        }
        catch (Exception)
        {
            // Corrupt / unsupported hash must not crash the API
            return LoginResult.Failure("Invalid credentials.");
        }

        if (!passwordValid)
            return LoginResult.Failure("Invalid credentials.");

        if (user.Status == "Inactive")
            return LoginResult.Failure("Your account has been deactivated. Please contact the salon owner.");

        user.RecordLogin();
        await _userRepository.SaveChangesAsync();

        var tokens = _tokenService.CreateTokenPair(user);
        var seesAll = await SeesAllAsync(user.Role, user.Email);
        return LoginResult.Success(Map(tokens, _permissions, seesAll));
    }

    private async Task<bool> SeesAllAsync(string role, string email)
    {
        if (!string.Equals(role, Roles.Staff, StringComparison.Ordinal))
            return true;

        var profile = await _staff.GetByEmailAsync(email);
        return profile is not null && !profile.IsDeleted && profile.SeesAll;
    }

    internal static LoginResponse Map(TokenPair tokens, IRolePermissionStore permissions, bool seesAll = true) => new()
    {
        Token = tokens.AccessToken,
        RefreshToken = tokens.RefreshToken,
        Role = tokens.Role,
        Email = tokens.Email,
        ExpiresAt = tokens.AccessTokenExpiresAt,
        RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt,
        MustChangePassword = tokens.MustChangePassword,
        Permissions = permissions.Get(tokens.Role),
        SeesAll = seesAll,
    };
}

public class RefreshTokenHandler
{
    private readonly ITokenService _tokenService;
    private readonly IRolePermissionStore _permissions;
    private readonly Domain.Interfaces.IStaffRepository _staff;

    public RefreshTokenHandler(
        ITokenService tokenService,
        IRolePermissionStore permissions,
        Domain.Interfaces.IStaffRepository staff)
    {
        _tokenService = tokenService;
        _permissions = permissions;
        _staff = staff;
    }

    public async Task<LoginResult> Handle(RefreshTokenCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            return LoginResult.Failure("Refresh token is required.");

        try
        {
            var tokens = await _tokenService.RefreshAsync(command.RefreshToken);
            var seesAll = true;
            if (string.Equals(tokens.Role, Roles.Staff, StringComparison.Ordinal))
            {
                var profile = await _staff.GetByEmailAsync(tokens.Email);
                seesAll = profile is not null && !profile.IsDeleted && profile.SeesAll;
            }
            return LoginResult.Success(LoginHandler.Map(tokens, _permissions, seesAll));
        }
        catch (DomainException ex)
        {
            return LoginResult.Failure(ex.Message);
        }
        catch (UnauthorizedException ex)
        {
            return LoginResult.Failure(ex.Message);
        }
    }
}

public class RefreshTokenCommand
{
    public string RefreshToken { get; set; } = default!;
}

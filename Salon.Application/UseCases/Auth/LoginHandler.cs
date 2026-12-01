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

    public LoginHandler(
        Domain.Interfaces.IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IRolePermissionStore permissions)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _permissions = permissions;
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
        return LoginResult.Success(Map(tokens, _permissions));
    }

    internal static LoginResponse Map(TokenPair tokens, IRolePermissionStore permissions) => new()
    {
        Token = tokens.AccessToken,
        RefreshToken = tokens.RefreshToken,
        Role = tokens.Role,
        Email = tokens.Email,
        ExpiresAt = tokens.AccessTokenExpiresAt,
        RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt,
        MustChangePassword = tokens.MustChangePassword,
        Permissions = permissions.Get(tokens.Role),
    };
}

public class RefreshTokenHandler
{
    private readonly ITokenService _tokenService;
    private readonly IRolePermissionStore _permissions;

    public RefreshTokenHandler(ITokenService tokenService, IRolePermissionStore permissions)
    {
        _tokenService = tokenService;
        _permissions = permissions;
    }

    public async Task<LoginResult> Handle(RefreshTokenCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            return LoginResult.Failure("Refresh token is required.");

        try
        {
            var tokens = await _tokenService.RefreshAsync(command.RefreshToken);
            return LoginResult.Success(LoginHandler.Map(tokens, _permissions));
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

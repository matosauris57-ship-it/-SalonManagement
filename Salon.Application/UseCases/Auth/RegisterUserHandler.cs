using Salon.Application.Common.Interfaces;
using Salon.Application.Security;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Auth;

/// <summary>
/// Creates a new user account with a hashed password.
/// Blocks duplicate email addresses.
/// </summary>
public class RegisterUserHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IIdentitySyncService _identitySync;

    public RegisterUserHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IIdentitySyncService identitySync)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _identitySync = identitySync;
    }

    public async Task<int> Handle(RegisterUserCommand command)
    {
        var existing = await _userRepository.GetByEmailAsync(command.Email);
        if (existing != null)
            throw new ApplicationException("Email already registered.");

        var hash = _passwordHasher.Hash(command.Password);
        var user = new User(command.Email, hash, command.Role);

        await _userRepository.AddAsync(user);
        await _identitySync.SyncUserAsync(user, command.Password);
        return user.Id;
    }
}
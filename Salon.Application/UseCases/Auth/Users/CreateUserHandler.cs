using Salon.Application.Auth;
using Salon.Application.Common.Interfaces;
using Salon.Application.DTOs;
using Salon.Application.Security;
using Salon.Application.UseCases.Users;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Auth.Users
{
    /// <summary>
    /// Creates a new user account with a system-generated temporary password.
    /// </summary>
    public class CreateUserHandler
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IIdentitySyncService _identitySync;

        public CreateUserHandler(
            IUserRepository userRepository,
            IPasswordHasher passwordHasher,
            IIdentitySyncService identitySync)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
            _identitySync = identitySync;
        }

        public async Task<CreateUserResult> Handle(CreateUserCommand command)
        {
            var validRoles = new[] { Roles.Owner, Roles.Reception, Roles.Staff };
            if (!validRoles.Contains(command.Role))
                throw new ApplicationException($"Invalid role '{command.Role}'. Must be Owner, Reception, or Staff.");

            var existing = await _userRepository.GetByEmailAsync(command.Email);
            if (existing != null)
                throw new ApplicationException("A user with this email already exists.");

            var generatedPassword = PasswordGenerator.Generate();
            var hash = _passwordHasher.Hash(generatedPassword);

            var user = new User(
                email: command.Email,
                passwordHash: hash,
                role: command.Role,
                mustChangePassword: true
            );

            await _userRepository.AddAsync(user);
            await _userRepository.SaveChangesAsync();
            await _identitySync.SyncUserAsync(user, generatedPassword);

            return new CreateUserResult
            {
                User = new UserDto
                {
                    Id = user.Id,
                    Email = user.Email,
                    Role = user.Role,
                    Status = user.Status,
                    MustChangePassword = user.MustChangePassword,
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginAt,
                },
                GeneratedPassword = generatedPassword,
            };
        }
    }
}

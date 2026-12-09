using Salon.Application.Auth;
using Salon.Application.Common.Interfaces;
using Salon.Application.Security;
using Salon.Application.UseCases.Users;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.StaffManagement;

/// <summary>
/// Creates the stylist login the first time a profile is saved with an email.
/// Returns the temporary password only for a brand-new account.
/// </summary>
public interface IStaffLoginService
{
    Task<string?> EnsureAsync(string? email);
}

public class StaffLoginService : IStaffLoginService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwords;
    private readonly IIdentitySyncService _identity;

    public StaffLoginService(IUserRepository users, IPasswordHasher passwords, IIdentitySyncService identity)
    {
        _users = users;
        _passwords = passwords;
        _identity = identity;
    }

    public async Task<string?> EnsureAsync(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var normalised = email.Trim().ToLowerInvariant();
        var existing = await _users.GetByEmailAsync(normalised);
        if (existing is not null)
        {
            if (existing.Role is Roles.Owner or Roles.Reception)
                throw new DomainException(
                    "Email belongs to another role.",
                    "Ese correo ya es una cuenta de dueño o de recepción.");
            return null;
        }

        var generated = PasswordGenerator.Generate();
        var user = new User(normalised, _passwords.Hash(generated), Roles.Staff, mustChangePassword: true);
        await _users.AddAsync(user);
        await _users.SaveChangesAsync();
        await _identity.SyncUserAsync(user, generated);
        return generated;
    }
}

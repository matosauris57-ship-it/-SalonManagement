using Microsoft.AspNetCore.Identity;
using Salon.Application.Auth;
using Salon.Application.Common.Interfaces;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Identity;

public class IdentitySyncService : IIdentitySyncService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public IdentitySyncService(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task EnsureRolesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var role in new[] { Roles.Owner, Roles.Reception, Roles.Staff })
        {
            if (!await _roleManager.RoleExistsAsync(role))
                await _roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    public async Task SyncUserAsync(User user, string? plainPassword = null, CancellationToken cancellationToken = default)
    {
        await EnsureRolesAsync(cancellationToken);

        var existing = await _userManager.FindByEmailAsync(user.Email);
        if (existing is null)
        {
            var appUser = new ApplicationUser
            {
                UserName = user.Email,
                Email = user.Email,
                EmailConfirmed = true,
                DomainUserId = user.Id,
                MustChangePassword = user.MustChangePassword,
                Status = user.Status,
                CreatedAtUtc = user.CreatedAt,
                LastLoginAtUtc = user.LastLoginAt
            };

            IdentityResult result;
            if (!string.IsNullOrWhiteSpace(plainPassword))
                result = await _userManager.CreateAsync(appUser, plainPassword);
            else
                result = await _userManager.CreateAsync(appUser);

            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));

            if (string.IsNullOrWhiteSpace(plainPassword))
            {
                appUser.PasswordHash = user.PasswordHash;
                await _userManager.UpdateAsync(appUser);
            }

            await _userManager.AddToRoleAsync(appUser, user.Role);
            return;
        }

        existing.DomainUserId = user.Id;
        existing.MustChangePassword = user.MustChangePassword;
        existing.Status = user.Status;
        existing.LastLoginAtUtc = user.LastLoginAt;
        existing.PasswordHash = user.PasswordHash;
        await _userManager.UpdateAsync(existing);

        var roles = await _userManager.GetRolesAsync(existing);
        if (!roles.Contains(user.Role))
        {
            if (roles.Count > 0)
                await _userManager.RemoveFromRolesAsync(existing, roles);
            await _userManager.AddToRoleAsync(existing, user.Role);
        }
    }
}

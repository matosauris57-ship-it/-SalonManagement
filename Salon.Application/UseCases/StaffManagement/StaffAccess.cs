using Salon.Application.Auth;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.StaffManagement;

/// <summary>
/// A stylist login sees only their own appointments unless their profile says otherwise.
/// Owner and reception are never limited.
/// </summary>
public class StaffAccess
{
    private readonly ICurrentUserService _current;
    private readonly IStaffRepository _staff;

    public StaffAccess(ICurrentUserService current, IStaffRepository staff)
    {
        _current = current;
        _staff = staff;
    }

    /// <summary>
    /// Null means no filter. Zero means the login is a stylist with no profile, so nothing matches.
    /// </summary>
    public async Task<int?> LimitToStaffIdAsync()
    {
        if (!string.Equals(_current.Role, Roles.Staff, StringComparison.Ordinal))
            return null;

        var profile = await _staff.GetByEmailAsync(_current.UserEmail);
        if (profile is null || profile.IsDeleted)
            return 0;
        if (profile.SeesAll)
            return null;
        return profile.Id;
    }
}

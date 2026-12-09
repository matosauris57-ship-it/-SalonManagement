using Salon.Application.DTOs.Staff;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.StaffManagement;

/// <summary>
/// Creates a new staff profile, default Mon–Sat working hours, and an audit entry.
/// </summary>
public class CreateStaffHandler
{
    private static readonly TimeSpan DefaultStart = new(9, 0, 0);
    private static readonly TimeSpan DefaultEnd = new(18, 0, 0);

    private readonly IStaffRepository _staffRepository;
    private readonly IStaffScheduleRepository _scheduleRepository;
    private readonly IAuditLogRepository _auditLog;
    private readonly ICurrentUserService _currentUser;
    private readonly IStaffLoginService _logins;

    public CreateStaffHandler(
        IStaffRepository staffRepository,
        IStaffScheduleRepository scheduleRepository,
        IAuditLogRepository auditLog,
        ICurrentUserService currentUser,
        IStaffLoginService logins)
    {
        _staffRepository = staffRepository;
        _scheduleRepository = scheduleRepository;
        _auditLog = auditLog;
        _currentUser = currentUser;
        _logins = logins;
    }

    public async Task<StaffDto> Handle(CreateStaffCommand command)
    {
        var staff = new Staff(
            command.FirstName,
            command.LastName,
            command.Phone,
            command.Role,
            command.Email);

        if (command.Specialisations.Any())
            staff.SetSpecialisations(command.Specialisations);
        staff.SetSeesAll(command.SeesAll);

        var password = await _logins.EnsureAsync(staff.Email);
        await _staffRepository.AddAsync(staff);

        // Default schedule so bookings work immediately (Mon–Sat 09:00–18:00).
        foreach (DayOfWeek day in new[]
                 {
                     DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                     DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
                 })
        {
            await _scheduleRepository.AddAsync(
                new StaffSchedule(staff.Id, day, DefaultStart, DefaultEnd));
        }

        await _auditLog.AddAsync(new AuditLog(
            entityName: "Staff",
            entityId: staff.Id,
            action: "Created",
            description: $"Staff profile '{staff.FullName}' ({staff.Role}) created by {_currentUser.UserEmail}.",
            changedBy: _currentUser.UserEmail,
            newValues: Snapshot(staff)));

        var dto = ToDto(staff);
        dto.GeneratedPassword = password;
        return dto;
    }

    internal static string Snapshot(Staff s) =>
        System.Text.Json.JsonSerializer.Serialize(new
        {
            s.FirstName,
            s.LastName,
            s.Phone,
            s.Email,
            s.Role,
            s.Status,
            s.SeesAll,
            s.Specialisations
        });

    internal static StaffDto ToDto(Staff s) => new()
    {
        Id = s.Id,
        FirstName = s.FirstName,
        LastName = s.LastName,
        FullName = s.FullName,
        Phone = s.Phone,
        Email = s.Email,
        Role = s.Role,
        SeesAll = s.SeesAll,
        Status = s.Status,
        Specialisations = s.GetSpecialisationIds(),
        IsDeleted = s.IsDeleted,
        DeletedAt = s.DeletedAt
    };
}

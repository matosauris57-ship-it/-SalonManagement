using System.Text.Json;
using Salon.Application.DTOs;
using Salon.Application.Scheduling;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Bookings;

public class UpdateBookingHandler
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IStaffRepository _staffRepository;
    private readonly IAuditLogRepository _auditLog;
    private readonly ICurrentUserService _currentUser;
    private readonly IStaffScheduleRepository _scheduleRepository;
    private readonly ISalonHours? _salonHours;

    /// <summary>Mensaje para la pantalla cuando el horario no permite el cambio. Null si se pudo actualizar.</summary>
    public string? Rejection { get; private set; }

    public UpdateBookingHandler(
        IBookingRepository bookingRepository,
        IServiceRepository serviceRepository,
        IStaffRepository staffRepository,
        IAuditLogRepository auditLog,
        ICurrentUserService currentUser,
        IStaffScheduleRepository scheduleRepository,
        ISalonHours? salonHours = null)
    {
        _bookingRepository = bookingRepository;
        _serviceRepository = serviceRepository;
        _staffRepository = staffRepository;
        _auditLog = auditLog;
        _currentUser = currentUser;
        _scheduleRepository = scheduleRepository;
        _salonHours = salonHours;
    }

    public async Task<BookingDto> Handle(UpdateBookingCommand command)
    {
        var booking = await _bookingRepository.GetByIdAsync(command.Id)
            ?? throw new NotFoundException("Booking", command.Id);

        var oldSnapshot = Snapshot(booking);

        var service = await _serviceRepository.GetByIdAsync(command.ServiceId)
            ?? throw new NotFoundException("Service", command.ServiceId);

        if (service.Status != "Active" || service.IsDeleted)
            throw new DomainException("Service is not available for booking.");

        var staff = await _staffRepository.GetByIdAsync(command.StaffId)
            ?? throw new NotFoundException("Staff", command.StaffId);

        if (staff.Status != "Active" || staff.IsDeleted)
            throw new DomainException("Staff member is not available for booking.");

        if (!staff.CanPerform(command.ServiceId))
            throw new DomainException("Staff member is not qualified to perform this service.");

        var endTime = command.StartTime.Add(TimeSpan.FromMinutes(service.DurationMinutes));
        var dayOfWeek = command.BookingDate.DayOfWeek;
        var schedule = await _scheduleRepository.GetByStaffIdAndDayAsync(command.StaffId, dayOfWeek);
        var scheduleRejection = BookingScheduleRules.Rejection(
            schedule, _salonHours, dayOfWeek, command.StartTime, endTime);
        if (scheduleRejection is not null)
        {
            Rejection = scheduleRejection;
            return null!;
        }

        var overlaps = await _bookingRepository.ExistsOverlappingBookingAsync(
            command.StaffId, command.BookingDate, command.StartTime, endTime, command.Id);

        booking.Update(command.StaffId, command.ServiceId,
            command.BookingDate, command.StartTime, endTime, service.BasePrice);
        booking.SetNotes(command.Notes);

        await _bookingRepository.UpdateAsync(booking);

        await _auditLog.AddAsync(new AuditLog(
            entityName: "Booking",
            entityId: booking.Id,
            action: "Updated",
            description: $"Booking #{booking.Id} updated by {_currentUser.UserEmail}.",
            changedBy: _currentUser.UserEmail,
            oldValues: oldSnapshot,
            newValues: Snapshot(booking)));

        var dto = ToDto(booking);
        if (overlaps)
            dto.Warning = "Este profesional ya tiene otra cita en ese horario. El cambio se guardará igual.";
        return dto;
    }

    private static string Snapshot(Booking b) => JsonSerializer.Serialize(new
    { b.StaffId, b.ServiceId, b.BookingDate, b.StartTime, b.EndTime, b.TotalPrice, b.Notes });

    private static BookingDto ToDto(Booking b) => new()
    {
        Id = b.Id,
        CustomerId = b.CustomerId,
        StaffId = b.StaffId,
        ServiceId = b.ServiceId,
        BookingDate = b.BookingDate,
        StartTime = b.StartTime,
        EndTime = b.EndTime,
        TotalPrice = b.TotalPrice,
        Status = b.Status.ToString(),
        Notes = b.Notes,
        IsDeleted = b.IsDeleted,
        DeletedAt = b.DeletedAt
    };
}

using System.Text.Json;
using Salon.Application.Common.Interfaces;
using Salon.Application.DTOs;
using Salon.Application.Scheduling;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Bookings;

/// <summary>
/// Creates a new booking with schedule and specialisation checks inside a transaction.
/// Several bookings may share the same staff member and time slot.
/// </summary>
public class CreateBookingHandler
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IStaffRepository _staffRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IAuditLogRepository _auditLog;
    private readonly ICurrentUserService _currentUser;
    private readonly IStaffScheduleRepository _scheduleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISalonHours? _salonHours;

    /// <summary>Mensaje para la pantalla cuando el horario no permite la cita. Null si se pudo crear.</summary>
    public string? Rejection { get; private set; }

    public CreateBookingHandler(
        IBookingRepository bookingRepository,
        IServiceRepository serviceRepository,
        IStaffRepository staffRepository,
        ICustomerRepository customerRepository,
        IAuditLogRepository auditLog,
        ICurrentUserService currentUser,
        IStaffScheduleRepository scheduleRepository,
        IUnitOfWork unitOfWork,
        ISalonHours? salonHours = null)
    {
        _bookingRepository = bookingRepository;
        _serviceRepository = serviceRepository;
        _staffRepository = staffRepository;
        _customerRepository = customerRepository;
        _auditLog = auditLog;
        _currentUser = currentUser;
        _scheduleRepository = scheduleRepository;
        _unitOfWork = unitOfWork;
        _salonHours = salonHours;
    }

    public async Task<BookingDto> Handle(CreateBookingCommand command)
    {
        Booking? created = null;
        string? scheduleRejection = null;
        string? overlapNotice = null;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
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

            _ = await _customerRepository.GetByIdAsync(command.CustomerId)
                ?? throw new NotFoundException("Customer", command.CustomerId);

            var endTime = command.StartTime.Add(TimeSpan.FromMinutes(service.DurationMinutes));
            var dayOfWeek = command.BookingDate.DayOfWeek;
            var schedule = await _scheduleRepository.GetByStaffIdAndDayAsync(command.StaffId, dayOfWeek);
            scheduleRejection = BookingScheduleRules.Rejection(
                schedule, _salonHours, dayOfWeek, command.StartTime, endTime);
            if (scheduleRejection is not null)
                return;

            var overlaps = await _bookingRepository.ExistsOverlappingBookingAsync(
                command.StaffId, command.BookingDate, command.StartTime, endTime);
            if (overlaps)
                overlapNotice = SameSlotMessage;

            var booking = new Booking(
                command.CustomerId, command.StaffId, command.ServiceId,
                command.BookingDate, command.StartTime, endTime, service.BasePrice);

            booking.SetNotes(command.Notes);
            await _bookingRepository.AddAsync(booking);

            await _auditLog.AddAsync(new AuditLog(
                entityName: "Booking",
                entityId: booking.Id,
                action: "Created",
                description: $"Booking #{booking.Id} created by {_currentUser.UserEmail}.",
                changedBy: _currentUser.UserEmail,
                newValues: Snapshot(booking)));

            created = booking;
        });

        if (scheduleRejection is not null)
        {
            Rejection = scheduleRejection;
            return null!;
        }

        var dto = ToDto(created!);
        dto.Warning = overlapNotice;
        return dto;
    }

    private const string SameSlotMessage =
        "Este profesional ya tiene otra cita en ese horario. La nueva se guardará igual.";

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

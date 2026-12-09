using Salon.Domain.Common;
using Salon.Domain.Enums;

namespace Salon.Domain.Entities;

/// <summary>
/// Core booking aggregate. Every business rule for a booking lives here.
/// No outside layer can put the booking into an invalid state.
/// </summary>
public class Booking : AuditableEntity, IBelongsToBranch
{
    /// <summary>Database primary key.</summary>
    public int Id { get; private set; }

    /// <summary>Branch where this appointment takes place.</summary>
    public int BranchId { get; private set; }

    public void AssignBranch(int branchId)
    {
        if (branchId <= 0)
            throw new DomainException("Branch is required.", "Elige una sucursal.");
        BranchId = branchId;
    }

    /// <summary>Customer who made the appointment.</summary>
    public int CustomerId { get; private set; }

    /// <summary>Staff member assigned to perform the service.</summary>
    public int StaffId { get; private set; }

    /// <summary>Service being performed.</summary>
    public int ServiceId { get; private set; }

    /// <summary>Calendar date of the appointment.</summary>
    public DateTime BookingDate { get; private set; }

    /// <summary>Time of day the appointment starts, e.g. 09:30:00.</summary>
    public TimeSpan StartTime { get; private set; }

    /// <summary>Time the appointment ends. Set as StartTime + service duration.</summary>
    public TimeSpan EndTime { get; private set; }

    /// <summary>
    /// Price snapshotted from the service at booking time so future
    /// price changes do not affect historical records.
    /// </summary>
    public decimal TotalPrice { get; private set; }

    /// <summary>Current lifecycle status.</summary>
    public BookingStatus Status { get; private set; }

    /// <summary>Star percent copied from the service when the visit is completed. Null on older visits.</summary>
    public int? LoyaltyStarPercent { get; private set; }

    /// <summary>Optional free-text notes. Maximum 500 characters.</summary>
    public string? Notes { get; private set; }

    /// <summary>Optimistic concurrency token.</summary>
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    /// <summary>Navigation: customer who booked.</summary>
    public Customer? Customer { get; private set; }

    /// <summary>Navigation: assigned staff member.</summary>
    public Staff? Staff { get; private set; }

    /// <summary>Navigation: booked service.</summary>
    public Service? Service { get; private set; }

    /// <summary>Required by EF Core. Do not call directly.</summary>
    protected Booking() { }

    /// <summary>
    /// Creates a new booking in Pending state.
    /// </summary>
    /// <param name="customerId">ID of the customer.</param>
    /// <param name="staffId">ID of the assigned staff member.</param>
    /// <param name="serviceId">ID of the service being booked.</param>
    /// <param name="bookingDate">Appointment date. Must not be in the past.</param>
    /// <param name="startTime">Time the appointment starts.</param>
    /// <param name="endTime">Time the appointment ends (startTime + service duration).</param>
    /// <param name="totalPrice">Price snapshotted from the service.</param>
    /// <exception cref="DomainException">Thrown when bookingDate is earlier than today.</exception>
    public Booking(int customerId, int staffId, int serviceId,
        DateTime bookingDate, TimeSpan startTime, TimeSpan endTime, decimal totalPrice)
    {
        if (bookingDate.Date < DateTime.UtcNow.Date)
            throw new DomainException("Cannot create a booking in the past.");

        CustomerId = customerId;
        StaffId = staffId;
        ServiceId = serviceId;
        BookingDate = bookingDate;
        StartTime = startTime;
        EndTime = endTime;
        TotalPrice = totalPrice;
        Status = BookingStatus.Pending;
    }

    /// <summary>
    /// Updates scheduling fields. Only allowed when the booking is Pending.
    /// </summary>
    /// <exception cref="DomainException">Thrown when not Pending or new date is in the past.</exception>
    public void Update(int staffId, int serviceId, DateTime bookingDate,
        TimeSpan startTime, TimeSpan endTime, decimal totalPrice)
    {
        if (Status != BookingStatus.Pending)
            throw new DomainException("Only Pending bookings can be updated.");

        if (bookingDate.Date < DateTime.UtcNow.Date)
            throw new DomainException("Cannot reschedule a booking to a past date.");

        StaffId = staffId;
        ServiceId = serviceId;
        BookingDate = bookingDate;
        StartTime = startTime;
        EndTime = endTime;
        TotalPrice = totalPrice;
    }

    /// <summary>Sets or clears the notes. Maximum 500 characters.</summary>
    /// <exception cref="DomainException">Thrown when notes exceed 500 characters.</exception>
    public void SetNotes(string? notes)
    {
        if (notes?.Length > 500)
            throw new DomainException("Notes cannot exceed 500 characters.");
        Notes = notes;
    }

    /// <summary>Transitions Pending → Confirmed.</summary>
    /// <exception cref="DomainException">Thrown when not Pending.</exception>
    public void Confirm()
    {
        if (Status != BookingStatus.Pending)
            throw new DomainException("Only pending bookings can be confirmed.");
        Status = BookingStatus.Confirmed;
    }

    /// <summary>Transitions Confirmed → Completed.</summary>
    /// <exception cref="DomainException">Thrown when not Confirmed.</exception>
    public void Complete()
    {
        if (Status != BookingStatus.Confirmed)
            throw new DomainException("Booking must be confirmed first.");
        Status = BookingStatus.Completed;
    }

    /// <summary>Stores the star percent earned for this completed visit. Later edits of the service do not change it.</summary>
    public void RememberLoyalty(int starPercent)
    {
        if (Status != BookingStatus.Completed)
            throw new DomainException("Loyalty is recorded when the visit is completed.");
        if (starPercent < 0 || starPercent > 100)
            throw new DomainException("Star percent must be between 0 and 100.", "El porcentaje de la estrellita debe estar entre 0 y 100.");
        LoyaltyStarPercent ??= starPercent;
    }

    /// <summary>Cancels the booking. Allowed from Pending or Confirmed state.</summary>
    /// <exception cref="DomainException">Thrown when already Completed or Cancelled.</exception>
    public void Cancel()
    {
        if (Status == BookingStatus.Completed)
            throw new DomainException("A Completed booking cannot be cancelled.");
        if (Status == BookingStatus.Cancelled)
            throw new DomainException("Booking is already cancelled.");
        Status = BookingStatus.Cancelled;
    }
}
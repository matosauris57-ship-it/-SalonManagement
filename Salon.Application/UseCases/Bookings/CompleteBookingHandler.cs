using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Bookings
{
    /// <summary>
    /// Confirms a Pending booking (Pending → Confirmed) and writes a "Confirmed" audit entry.
    /// Only Owner or Reception roles may call this.
    /// </summary>
    public class CompleteBookingHandler
    {
        private readonly IBookingRepository _bookingRepository;
        private readonly IServiceRepository _services;
        private readonly IAuditLogRepository _auditLog;
        private readonly ICurrentUserService _currentUser;

        public CompleteBookingHandler(
            IBookingRepository bookingRepository,
            IServiceRepository services,
            IAuditLogRepository auditLog,
            ICurrentUserService currentUser)
        {
            _bookingRepository = bookingRepository;
            _services = services;
            _auditLog = auditLog;
            _currentUser = currentUser;
        }

        /// <summary>
        /// Complete the booking with the given <paramref name="bookingId"/>.
        /// </summary>
        /// <exception cref="NotFoundException">Thrown when the booking does not exist.</exception>
        /// <exception cref="DomainException">Thrown when the booking is not Pending.</exception>
        public async Task Handle(int bookingId)
        {
            var booking = await _bookingRepository.GetByIdAsync(bookingId)
                ?? throw new NotFoundException("Booking", bookingId);

            booking.Complete();
            var service = await _services.GetByIdAsync(booking.ServiceId);
            booking.RememberLoyalty(service?.StarPercent ?? 0);
            await _bookingRepository.UpdateAsync(booking);

            await _auditLog.AddAsync(new AuditLog(
                entityName: "Booking",
                entityId: booking.Id,
                action: "Completed",
                description: $"Booking #{booking.Id} Completed by {_currentUser.UserEmail}.",
                changedBy: _currentUser.UserEmail));
        }
    }
}

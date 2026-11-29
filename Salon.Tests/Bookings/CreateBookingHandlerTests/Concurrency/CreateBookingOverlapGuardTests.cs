using FluentAssertions;
using Moq;
using Salon.Application.Common.Interfaces;
using Salon.Application.UseCases.Bookings;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;
using Salon.Tests.Helpers;

namespace Salon.Tests.Bookings.CreateBookingHandlerTests.Concurrency;

public class CreateBookingOverlapGuardTests
{
    [Fact]
    public async Task Handle_WhenOverlapDetectedInsideTransaction_ThrowsDomainException()
    {
        var bookingRepo = new Mock<IBookingRepository>();
        var serviceRepo = new Mock<IServiceRepository>();
        var staffRepo = new Mock<IStaffRepository>();
        var customerRepo = new Mock<ICustomerRepository>();
        var audit = new Mock<IAuditLogRepository>();
        var currentUser = new Mock<ICurrentUserService>();
        var scheduleRepo = new Mock<IStaffScheduleRepository>();
        var uow = new Mock<IUnitOfWork>();

        currentUser.Setup(x => x.UserEmail).Returns("reception@salon.com");

        var service = new ServiceBuilder().WithId(1).WithDuration(60).WithBasePrice(100m).Build();
        serviceRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(service);

        var staff = new Staff("Ada", "Stylist", "000", "Stylist");
        typeof(Staff).GetProperty("Id")!.SetValue(staff, 2);
        staff.SetStatus("Active");
        staffRepo.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(staff);

        var customer = new Customer("Pat", "Client", "000");
        typeof(Customer).GetProperty("Id")!.SetValue(customer, 1);
        customerRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(customer);

        scheduleRepo.Setup(r => r.GetByStaffIdAndDayAsync(2, DayOfWeek.Monday))
            .ReturnsAsync(new StaffSchedule(2, DayOfWeek.Monday, new TimeSpan(8, 0, 0), new TimeSpan(18, 0, 0)));

        bookingRepo.Setup(r => r.ExistsOverlappingBookingAsync(
                It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>(), null))
            .ReturnsAsync(true);

        uow.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((action, ct) => action(ct));

        var handler = new CreateBookingHandler(
            bookingRepo.Object, serviceRepo.Object, staffRepo.Object, customerRepo.Object,
            audit.Object, currentUser.Object, scheduleRepo.Object, uow.Object);

        var act = () => handler.Handle(new CreateBookingCommand
        {
            CustomerId = 1,
            StaffId = 2,
            ServiceId = 1,
            BookingDate = new DateTime(2027, 6, 14),
            StartTime = new TimeSpan(10, 0, 0)
        });

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*already booked*");

        bookingRepo.Verify(r => r.AddAsync(It.IsAny<Booking>()), Times.Never);
    }
}

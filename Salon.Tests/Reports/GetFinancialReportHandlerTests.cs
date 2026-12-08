using System.Reflection;
using FluentAssertions;
using Moq;
using Salon.Application.UseCases.Reports;
using Salon.Domain.Entities;
using Salon.Domain.Enums;
using Salon.Domain.Interfaces;
using Salon.Tests.Helpers;

namespace Salon.Tests.Reports;

public class GetFinancialReportHandlerTests
{
    private readonly Mock<IBookingRepository> _bookings = new();
    private readonly Mock<ISaleRepository> _sales = new();
    private readonly Mock<IServiceRepository> _services = new();
    private readonly Mock<ICustomerRepository> _customers = new();
    private readonly Mock<IStaffRepository> _staff = new();
    private readonly GetFinancialReportHandler _handler;

    public GetFinancialReportHandlerTests()
    {
        _handler = new GetFinancialReportHandler(
            _bookings.Object,
            _sales.Object,
            _services.Object,
            _customers.Object,
            _staff.Object);
    }

    [Fact]
    public async Task Handle_CountsGrossRefundsAndVoidsSeparately()
    {
        var booking = new BookingBuilder().WithId(1).WithCustomerId(4).WithStaffId(7).WithServiceId(3)
            .WithStatus(BookingStatus.Completed).Build();
        var service = new Service("Corte", 45, 300m);
        SetId(service, 3);
        var customer = new Customer("Ana", "Ruiz", "600111222");
        SetId(customer, 4);
        var staff = new Staff("Leo", "Díaz", "600000000", "Stylist");
        SetId(staff, 7);

        var paid = new SaleBuilder().WithId(1).WithBookingId(1).WithAmount(500m).WithMethod("Card")
            .WithStatus(SaleStatus.Paid).Build();
        var refundedOriginal = new SaleBuilder().WithId(2).WithBookingId(1).WithAmount(200m).WithMethod("Cash")
            .WithStatus(SaleStatus.Refunded).Build();
        var refund = new SaleBuilder().WithId(3).WithBookingId(1).WithAmount(80m).WithMethod("Cash")
            .WithStatus(SaleStatus.Refunded).Build();
        SetAmount(refund, -80m);
        var voided = new SaleBuilder().WithId(4).WithBookingId(1).WithAmount(40m).WithMethod("Cash")
            .WithStatus(SaleStatus.Voided).Build();

        var from = DateTime.UtcNow.Date.AddDays(-2);
        var to = DateTime.UtcNow.Date.AddDays(3);

        _bookings.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new List<Booking> { booking });
        _sales.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new List<Sale> { paid, refundedOriginal, refund, voided });
        _services.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Service> { service });
        _customers.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Customer> { customer });
        _staff.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Staff> { staff });

        var report = await _handler.Handle(from, to);

        report.GrossRevenue.Should().Be(700m);
        report.TotalRefunded.Should().Be(80m);
        report.TotalVoided.Should().Be(40m);
        report.NetRevenue.Should().Be(620m);
        report.PaymentCount.Should().Be(2);
        report.RefundCount.Should().Be(1);
        report.VoidCount.Should().Be(1);
        report.CompletedBookings.Should().Be(1);
        report.Services.Should().ContainSingle(row => row.ServiceName == "Corte" && row.Net == 620m);
        report.Movements.Should().Contain(row =>
            row.SaleId == 1 && row.CustomerName == "Ana Ruiz" && row.StaffName == "Leo Díaz");
        report.RevenueByMethod.Should().Contain(row => row.Label == "Card" && row.Amount == 500m);
        report.RevenueByMethod.Should().Contain(row => row.Label == "Cash" && row.Amount == 120m);
    }

    private static void SetId(object entity, int id)
    {
        entity.GetType().GetProperty("Id", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
            .SetValue(entity, id);
    }

    private static void SetAmount(Sale sale, decimal amount)
    {
        typeof(Sale).GetProperty("AmountPaid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
            .SetValue(sale, amount);
    }
}

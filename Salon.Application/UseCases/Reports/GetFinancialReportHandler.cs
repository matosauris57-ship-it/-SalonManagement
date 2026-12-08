using Salon.Application.DTOs.Reports;
using Salon.Domain.Entities;
using Salon.Domain.Enums;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Reports;

/// <summary>
/// Builds the financial report for PDF and Excel export.
/// </summary>
public class GetFinancialReportHandler
{
    private readonly IBookingRepository _bookings;
    private readonly ISaleRepository _sales;
    private readonly IServiceRepository _services;
    private readonly ICustomerRepository _customers;
    private readonly IStaffRepository _staff;

    public GetFinancialReportHandler(
        IBookingRepository bookings,
        ISaleRepository sales,
        IServiceRepository services,
        ICustomerRepository customers,
        IStaffRepository staff)
    {
        _bookings = bookings;
        _sales = sales;
        _services = services;
        _customers = customers;
        _staff = staff;
    }

    public async Task<FinancialReportDto> Handle(DateTime from, DateTime to)
    {
        var fromDate = from.Date;
        var toDate = to.Date;
        var toInclusive = toDate.AddDays(1).AddTicks(-1);

        var bookingList = (await _bookings.GetByDateRangeAsync(fromDate, toInclusive)).ToList();
        var saleList = await _sales.GetByDateRangeAsync(fromDate, toInclusive);
        var serviceList = (await _services.GetAllAsync()).ToList();
        var customerList = (await _customers.GetAllAsync()).ToList();
        var staffList = (await _staff.GetAllAsync()).ToList();

        var serviceNames = serviceList.ToDictionary(s => s.Id, s => s.Name);
        var customerNames = customerList.ToDictionary(c => c.Id, c => c.FullName);
        var staffNames = staffList.ToDictionary(s => s.Id, s => s.FullName);
        var bookingsById = bookingList.ToDictionary(b => b.Id);

        var payments = saleList.Where(s => s.AmountPaid > 0 && s.Status != SaleStatus.Voided).ToList();
        var refunds = saleList.Where(s => s.AmountPaid < 0).ToList();
        var voids = saleList.Where(s => s.Status == SaleStatus.Voided).ToList();

        var gross = payments.Sum(s => s.AmountPaid);
        var refunded = refunds.Sum(s => Math.Abs(s.AmountPaid));
        var voided = voids.Sum(s => s.AmountPaid);
        var net = gross - refunded;

        var report = new FinancialReportDto
        {
            From = fromDate,
            To = toDate,
            GeneratedAtUtc = DateTime.UtcNow,
            GrossRevenue = gross,
            TotalRefunded = refunded,
            TotalVoided = voided,
            NetRevenue = net,
            PaymentCount = payments.Count,
            RefundCount = refunds.Count,
            VoidCount = voids.Count,
            TotalBookings = bookingList.Count,
            CompletedBookings = bookingList.Count(b => b.Status == BookingStatus.Completed),
            NewCustomers = customerList.Count(c => c.CreatedAt >= fromDate && c.CreatedAt <= toInclusive),
            AveragePerBooking = bookingList.Count > 0 ? Math.Round(net / bookingList.Count, 2) : 0,
            RevenueByMethod = NetByMethod(payments, refunds),
            Daily = DailyRows(fromDate, toDate, payments, refunds, bookingList),
            BookingsByStatus = StatusRows(bookingList),
            BookingsByWeekday = WeekdayRows(bookingList),
            Services = ServiceRows(bookingList, saleList, serviceNames),
            Movements = saleList
                .OrderBy(s => s.PaidAt)
                .ThenBy(s => s.Id)
                .Select(s => ToMovement(s, bookingsById, customerNames, serviceNames, staffNames))
                .ToList(),
        };

        return report;
    }

    private static List<LabeledAmountDto> NetByMethod(List<Sale> payments, List<Sale> refunds)
    {
        var methods = new[] { "Cash", "Card", "EFT", "Voucher" };
        return methods
            .Select(method =>
            {
                var inn = payments.Where(s => s.PaymentMethod == method).Sum(s => s.AmountPaid);
                var outt = refunds.Where(s => s.PaymentMethod == method).Sum(s => Math.Abs(s.AmountPaid));
                return new LabeledAmountDto { Label = method, Amount = inn - outt };
            })
            .Where(row => row.Amount != 0)
            .ToList();
    }

    private static List<DailyReportRowDto> DailyRows(
        DateTime fromDate,
        DateTime toDate,
        List<Sale> payments,
        List<Sale> refunds,
        List<Booking> bookings)
    {
        var rows = new List<DailyReportRowDto>();
        for (var day = fromDate; day <= toDate; day = day.AddDays(1))
        {
            var gross = payments.Where(s => s.PaidAt.Date == day).Sum(s => s.AmountPaid);
            var refunded = refunds.Where(s => s.PaidAt.Date == day).Sum(s => Math.Abs(s.AmountPaid));
            rows.Add(new DailyReportRowDto
            {
                Date = day.ToString("yyyy-MM-dd"),
                Gross = gross,
                Refunds = refunded,
                Net = gross - refunded,
                Bookings = bookings.Count(b => b.BookingDate.Date == day),
            });
        }

        return rows;
    }

    private static List<LabeledCountDto> StatusRows(List<Booking> bookings)
    {
        var order = new[] { "Pending", "Confirmed", "Completed", "Cancelled" };
        return order
            .Select(status => new LabeledCountDto
            {
                Label = status,
                Count = bookings.Count(b => b.Status.ToString() == status),
            })
            .ToList();
    }

    private static List<LabeledCountDto> WeekdayRows(List<Booking> bookings)
    {
        var order = new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
        };

        return order
            .Select(day => new LabeledCountDto
            {
                Label = day.ToString(),
                Count = bookings.Count(b => b.BookingDate.DayOfWeek == day),
            })
            .ToList();
    }

    private static List<ServiceReportRowDto> ServiceRows(
        List<Booking> bookings,
        List<Sale> sales,
        Dictionary<int, string> serviceNames)
    {
        string NameFor(Sale sale)
        {
            var booking = bookings.FirstOrDefault(b => b.Id == sale.BookingId);
            if (booking is null)
                return "Otras citas";
            return serviceNames.TryGetValue(booking.ServiceId, out var name)
                ? name
                : $"Servicio #{booking.ServiceId}";
        }

        var counted = sales.Where(s => s.Status != SaleStatus.Voided).ToList();
        var bookingCounts = bookings
            .GroupBy(b => serviceNames.TryGetValue(b.ServiceId, out var name) ? name : $"Servicio #{b.ServiceId}")
            .ToDictionary(g => g.Key, g => g.Count());

        return counted
            .GroupBy(NameFor)
            .Select(g => new ServiceReportRowDto
            {
                ServiceName = g.Key,
                Bookings = bookingCounts.TryGetValue(g.Key, out var count) ? count : 0,
                Net = g.Sum(s => s.AmountPaid),
            })
            .OrderByDescending(row => row.Net)
            .ThenBy(row => row.ServiceName)
            .ToList();
    }

    private static FinancialMovementDto ToMovement(
        Sale sale,
        Dictionary<int, Booking> bookingsById,
        Dictionary<int, string> customerNames,
        Dictionary<int, string> serviceNames,
        Dictionary<int, string> staffNames)
    {
        bookingsById.TryGetValue(sale.BookingId, out var booking);

        var customer = "—";
        var service = "—";
        var staff = "—";
        if (booking is not null)
        {
            customer = customerNames.TryGetValue(booking.CustomerId, out var customerName)
                ? customerName
                : $"Cliente #{booking.CustomerId}";
            service = serviceNames.TryGetValue(booking.ServiceId, out var serviceName)
                ? serviceName
                : $"Servicio #{booking.ServiceId}";
            staff = staffNames.TryGetValue(booking.StaffId, out var staffName)
                ? staffName
                : $"Profesional #{booking.StaffId}";
        }

        return new FinancialMovementDto
        {
            PaidAt = sale.PaidAt,
            SaleId = sale.Id,
            BookingId = sale.BookingId,
            CustomerName = customer,
            ServiceName = service,
            StaffName = staff,
            PaymentMethod = sale.PaymentMethod,
            Status = sale.Status.ToString(),
            Amount = sale.AmountPaid,
            Notes = sale.Notes,
        };
    }
}

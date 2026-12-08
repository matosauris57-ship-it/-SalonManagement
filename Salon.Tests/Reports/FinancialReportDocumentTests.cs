using ClosedXML.Excel;
using FluentAssertions;
using Salon.Application.DTOs.Reports;
using Salon.Infrastructure.Reports;

namespace Salon.Tests.Reports;

public class FinancialReportDocumentTests
{
    [Fact]
    public void WriteExcel_IncludesSummaryAndMovementSheets()
    {
        var bytes = new FinancialReportDocument().WriteExcel(Sample());

        bytes[0].Should().Be((byte)0x50);
        bytes[1].Should().Be((byte)0x4B);

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        workbook.Worksheets.Should().Contain(sheet => sheet.Name == "Resumen");
        workbook.Worksheets.Should().Contain(sheet => sheet.Name == "Movimientos");

        var movements = workbook.Worksheet("Movimientos");
        movements.Cell(2, 4).GetString().Should().Be("Ana Ruiz");
        movements.Cell(2, 7).GetString().Should().Be("Tarjeta");
        movements.Cell(2, 8).GetString().Should().Be("Pagada");
    }

    [Fact]
    public void WritePdf_StartsWithPdfHeader()
    {
        var bytes = new FinancialReportDocument().WritePdf(Sample());
        System.Text.Encoding.ASCII.GetString(bytes, 0, 5).Should().Be("%PDF-");
    }

    private static FinancialReportDto Sample() => new()
    {
        From = new DateTime(2026, 12, 1),
        To = new DateTime(2026, 12, 8),
        GeneratedAtUtc = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc),
        GrossRevenue = 500m,
        NetRevenue = 500m,
        PaymentCount = 1,
        TotalBookings = 1,
        RevenueByMethod = [new LabeledAmountDto { Label = "Card", Amount = 500m }],
        Daily =
        [
            new DailyReportRowDto { Date = "2026-12-01", Gross = 500m, Net = 500m, Bookings = 1 },
        ],
        BookingsByStatus = [new LabeledCountDto { Label = "Completed", Count = 1 }],
        BookingsByWeekday = [new LabeledCountDto { Label = "Monday", Count = 1 }],
        Services = [new ServiceReportRowDto { ServiceName = "Corte", Bookings = 1, Net = 500m }],
        Movements =
        [
            new FinancialMovementDto
            {
                PaidAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
                SaleId = 9,
                BookingId = 3,
                CustomerName = "Ana Ruiz",
                ServiceName = "Corte",
                StaffName = "Leo Díaz",
                PaymentMethod = "Card",
                Status = "Paid",
                Amount = 500m,
            },
        ],
    };
}

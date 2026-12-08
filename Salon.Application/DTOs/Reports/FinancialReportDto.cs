namespace Salon.Application.DTOs.Reports;

/// <summary>
/// Financial snapshot for a date range. Amounts are in the salon currency.
/// Gross counts every payment that was taken (including ones later refunded).
/// Voids are excluded. Net is gross minus refunds.
/// </summary>
public class FinancialReportDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public DateTime GeneratedAtUtc { get; set; }

    public decimal GrossRevenue { get; set; }
    public decimal TotalRefunded { get; set; }
    public decimal TotalVoided { get; set; }
    public decimal NetRevenue { get; set; }
    public int PaymentCount { get; set; }
    public int RefundCount { get; set; }
    public int VoidCount { get; set; }

    public int TotalBookings { get; set; }
    public int CompletedBookings { get; set; }
    public int NewCustomers { get; set; }
    public decimal AveragePerBooking { get; set; }

    public List<LabeledAmountDto> RevenueByMethod { get; set; } = new();
    public List<DailyReportRowDto> Daily { get; set; } = new();
    public List<LabeledCountDto> BookingsByStatus { get; set; } = new();
    public List<LabeledCountDto> BookingsByWeekday { get; set; } = new();
    public List<ServiceReportRowDto> Services { get; set; } = new();
    public List<FinancialMovementDto> Movements { get; set; } = new();
}

public class LabeledAmountDto
{
    public string Label { get; set; } = "";
    public decimal Amount { get; set; }
}

public class LabeledCountDto
{
    public string Label { get; set; } = "";
    public int Count { get; set; }
}

public class DailyReportRowDto
{
    public string Date { get; set; } = "";
    public decimal Gross { get; set; }
    public decimal Refunds { get; set; }
    public decimal Net { get; set; }
    public int Bookings { get; set; }
}

public class ServiceReportRowDto
{
    public string ServiceName { get; set; } = "";
    public int Bookings { get; set; }
    public decimal Net { get; set; }
}

public class FinancialMovementDto
{
    public DateTime PaidAt { get; set; }
    public int SaleId { get; set; }
    public int BookingId { get; set; }
    public string CustomerName { get; set; } = "";
    public string ServiceName { get; set; } = "";
    public string StaffName { get; set; } = "";
    /// <summary>Cash | Card | EFT | Voucher</summary>
    public string PaymentMethod { get; set; } = "";
    /// <summary>Paid | Refunded | Voided</summary>
    public string Status { get; set; } = "";
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
}

using Salon.Application.Common.Interfaces;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Reconciliation;

public class MethodAmountDto
{
    public string Method { get; set; } = "";
    public decimal Amount { get; set; }
}

public class ClosedDayDto
{
    public int Id { get; set; }
    public string Date { get; set; } = "";
    public decimal GrossRevenue { get; set; }
    public decimal TotalRefunded { get; set; }
    public decimal TotalVoided { get; set; }
    public decimal NetRevenue { get; set; }
    public decimal OpeningFloat { get; set; }
    public decimal ExpectedCash { get; set; }
    public decimal CountedCash { get; set; }
    public decimal Variance { get; set; }
    public string ClosedByEmail { get; set; } = "";
    public DateTime ClosedAtUtc { get; set; }
    public string? Notes { get; set; }
    public List<MethodAmountDto> ByMethod { get; set; } = new();
}

public class DailyReconciliationViewDto
{
    public string Date { get; set; } = "";
    public bool IsClosed { get; set; }
    public decimal GrossRevenue { get; set; }
    public decimal TotalRefunded { get; set; }
    public decimal TotalVoided { get; set; }
    public decimal NetRevenue { get; set; }
    public decimal SuggestedOpeningFloat { get; set; }
    public bool DrawerIsOpen { get; set; }
    public List<MethodAmountDto> ByMethod { get; set; } = new();
    public ClosedDayDto? Closed { get; set; }
}

public class CloseDayCommand
{
    public DateTime Date { get; set; }
    public decimal OpeningFloat { get; set; }
    public decimal CountedCash { get; set; }
    public string? Notes { get; set; }
}

public class GetDailyReconciliationHandler
{
    private readonly ISaleRepository _sales;
    private readonly IDailyReconciliationRepository _days;
    private readonly ICashDrawerRepository _drawer;

    public GetDailyReconciliationHandler(
        ISaleRepository sales,
        IDailyReconciliationRepository days,
        ICashDrawerRepository drawer)
    {
        _sales = sales;
        _days = days;
        _drawer = drawer;
    }

    public async Task<DailyReconciliationViewDto> Handle(DateTime date)
    {
        var day = date.Date;
        var saved = await _days.GetByDateAsync(day);
        if (saved is not null)
        {
            return new DailyReconciliationViewDto
            {
                Date = day.ToString("yyyy-MM-dd"),
                IsClosed = true,
                GrossRevenue = saved.GrossRevenue,
                TotalRefunded = saved.TotalRefunded,
                TotalVoided = saved.TotalVoided,
                NetRevenue = saved.NetRevenue,
                SuggestedOpeningFloat = saved.OpeningFloat,
                DrawerIsOpen = false,
                ByMethod = Methods(saved.CashNet, saved.CardNet, saved.EftNet, saved.VoucherNet),
                Closed = Map(saved),
            };
        }

        var totals = DailyReconciliationMath.FromSales(await _sales.GetByDateRangeAsync(day, day));
        var open = day == DateTime.UtcNow.Date ? await _drawer.GetOpenSessionAsync() : null;

        return new DailyReconciliationViewDto
        {
            Date = day.ToString("yyyy-MM-dd"),
            IsClosed = false,
            GrossRevenue = totals.Gross,
            TotalRefunded = totals.Refunded,
            TotalVoided = totals.Voided,
            NetRevenue = totals.Net,
            SuggestedOpeningFloat = open?.OpeningFloat ?? 0,
            DrawerIsOpen = open is not null,
            ByMethod = Methods(totals.CashNet, totals.CardNet, totals.EftNet, totals.VoucherNet),
        };
    }

    internal static ClosedDayDto Map(DailyReconciliation saved) => new()
    {
        Id = saved.Id,
        Date = saved.BusinessDate.ToString("yyyy-MM-dd"),
        GrossRevenue = saved.GrossRevenue,
        TotalRefunded = saved.TotalRefunded,
        TotalVoided = saved.TotalVoided,
        NetRevenue = saved.NetRevenue,
        OpeningFloat = saved.OpeningFloat,
        ExpectedCash = saved.ExpectedCash,
        CountedCash = saved.CountedCash,
        Variance = saved.Variance,
        ClosedByEmail = saved.ClosedByEmail,
        ClosedAtUtc = saved.ClosedAtUtc,
        Notes = saved.Notes,
        ByMethod = Methods(saved.CashNet, saved.CardNet, saved.EftNet, saved.VoucherNet),
    };

    private static List<MethodAmountDto> Methods(decimal cash, decimal card, decimal eft, decimal voucher) =>
    [
        new() { Method = "Cash", Amount = cash },
        new() { Method = "Card", Amount = card },
        new() { Method = "EFT", Amount = eft },
        new() { Method = "Voucher", Amount = voucher },
    ];
}

public class CloseDayHandler
{
    private readonly ISaleRepository _sales;
    private readonly IDailyReconciliationRepository _days;
    private readonly ICashDrawerRepository _drawer;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public CloseDayHandler(
        ISaleRepository sales,
        IDailyReconciliationRepository days,
        ICashDrawerRepository drawer,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork)
    {
        _sales = sales;
        _days = days;
        _drawer = drawer;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<ClosedDayDto> Handle(CloseDayCommand command)
    {
        var day = command.Date.Date;
        if (day > DateTime.UtcNow.Date)
            throw new DomainException("Cannot close a future day.", "No se puede cerrar un día que todavía no llega.");

        if (await _days.GetByDateAsync(day) is not null)
            throw new DomainException("Day is already closed.", "Ese día ya está cerrado. El cierre no se puede cambiar.");

        var totals = DailyReconciliationMath.FromSales(await _sales.GetByDateRangeAsync(day, day));
        var open = day == DateTime.UtcNow.Date ? await _drawer.GetOpenSessionAsync() : null;
        var openingFloat = open?.OpeningFloat ?? command.OpeningFloat;

        var record = new DailyReconciliation(
            day,
            totals.Gross,
            totals.Refunded,
            totals.Voided,
            totals.CashNet,
            totals.CardNet,
            totals.EftNet,
            totals.VoucherNet,
            openingFloat,
            command.CountedCash,
            _currentUser.UserId,
            _currentUser.UserEmail,
            command.Notes);

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _days.AddAsync(record, ct);
            if (open is not null)
            {
                open.Close(open.OpenedByStaffId, command.CountedCash, record.ExpectedCash, command.Notes);
                await _drawer.UpdateAsync(open, ct);
            }
        });

        return GetDailyReconciliationHandler.Map(record);
    }
}

public class GetRecentReconciliationsHandler
{
    private readonly IDailyReconciliationRepository _days;
    public GetRecentReconciliationsHandler(IDailyReconciliationRepository days) => _days = days;

    public async Task<IReadOnlyList<ClosedDayDto>> Handle()
        => (await _days.GetRecentAsync()).Select(GetDailyReconciliationHandler.Map).ToList();
}

using Salon.Domain.Entities;
using Salon.Domain.Enums;

namespace Salon.Application.UseCases.Reconciliation;

public sealed class DayTotals
{
    public decimal Gross { get; init; }
    public decimal Refunded { get; init; }
    public decimal Voided { get; init; }
    public decimal Net => Gross - Refunded;
    public decimal CashNet { get; init; }
    public decimal CardNet { get; init; }
    public decimal EftNet { get; init; }
    public decimal VoucherNet { get; init; }
}

public static class DailyReconciliationMath
{
    public static DayTotals FromSales(IEnumerable<Sale> sales)
    {
        var list = sales.ToList();
        var payments = list.Where(s => s.AmountPaid > 0 && s.Status != SaleStatus.Voided).ToList();
        var refunds = list.Where(s => s.AmountPaid < 0).ToList();
        var voids = list.Where(s => s.Status == SaleStatus.Voided).ToList();

        return new DayTotals
        {
            Gross = payments.Sum(s => s.AmountPaid),
            Refunded = refunds.Sum(s => Math.Abs(s.AmountPaid)),
            Voided = voids.Sum(s => s.AmountPaid),
            CashNet = Net(payments, refunds, "Cash"),
            CardNet = Net(payments, refunds, "Card"),
            EftNet = Net(payments, refunds, "EFT"),
            VoucherNet = Net(payments, refunds, "Voucher"),
        };
    }

    private static decimal Net(List<Sale> payments, List<Sale> refunds, string method)
    {
        var inn = payments.Where(s => s.PaymentMethod == method).Sum(s => s.AmountPaid);
        var outt = refunds.Where(s => s.PaymentMethod == method).Sum(s => Math.Abs(s.AmountPaid));
        return inn - outt;
    }
}

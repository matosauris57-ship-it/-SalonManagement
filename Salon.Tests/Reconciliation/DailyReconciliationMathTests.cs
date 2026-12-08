using FluentAssertions;
using Salon.Application.UseCases.Reconciliation;
using Salon.Domain.Enums;
using Salon.Tests.Helpers;

namespace Salon.Tests.Reconciliation;

public class DailyReconciliationMathTests
{
    [Fact]
    public void FromSales_KeepsVoidsOutAndNetsRefundsByMethod()
    {
        var card = new SaleBuilder().WithId(1).WithAmount(500m).WithMethod("Card").WithStatus(SaleStatus.Paid).Build();
        var cash = new SaleBuilder().WithId(2).WithAmount(200m).WithMethod("Cash").WithStatus(SaleStatus.Refunded).Build();
        var refund = new SaleBuilder().WithId(3).WithAmount(80m).WithMethod("Cash").WithStatus(SaleStatus.Refunded).Build();
        SetAmount(refund, -80m);
        var voided = new SaleBuilder().WithId(4).WithAmount(40m).WithMethod("Cash").WithStatus(SaleStatus.Voided).Build();

        var totals = DailyReconciliationMath.FromSales([card, cash, refund, voided]);

        totals.Gross.Should().Be(700m);
        totals.Refunded.Should().Be(80m);
        totals.Voided.Should().Be(40m);
        totals.Net.Should().Be(620m);
        totals.CardNet.Should().Be(500m);
        totals.CashNet.Should().Be(120m);
    }

    private static void SetAmount(Salon.Domain.Entities.Sale sale, decimal amount)
    {
        typeof(Salon.Domain.Entities.Sale)
            .GetProperty("AmountPaid")!
            .SetValue(sale, amount);
    }
}

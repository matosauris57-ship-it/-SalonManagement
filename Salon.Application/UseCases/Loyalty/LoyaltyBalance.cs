using System.Globalization;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Loyalty;

public sealed record LoyaltyView(double Points, bool GiftReady, string? LastVisit, int EarnedPercent, double Stars);

public class LoyaltyBalance
{
    public const int Goal = 10;
    public const int GiftPercent = 1000;

    private readonly ICustomerRepository _customers;

    public LoyaltyBalance(ICustomerRepository customers) => _customers = customers;

    public async Task<LoyaltyView> ForAsync(Customer customer)
    {
        var earned = await _customers.SumLoyaltyPercentAsync(customer.Id);
        var available = earned - customer.LoyaltyGiftsRedeemed * GiftPercent - customer.LoyaltyPointsSpent;
        if (available < 0)
            available = 0;

        var ready = available >= GiftPercent;
        var stars = Math.Round(available / 100.0, 1);
        var points = ready ? Goal : stars;
        var last = customer.LastVisitAt?.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("es-ES"));
        return new LoyaltyView(points, ready, last, earned, stars);
    }
}

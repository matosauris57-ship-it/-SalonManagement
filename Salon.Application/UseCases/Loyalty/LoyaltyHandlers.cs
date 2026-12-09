using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Loyalty;

public class PublicLoyaltyCardDto
{
    public string Name { get; set; } = string.Empty;
    public double Points { get; set; }
    public int Goal { get; set; } = LoyaltyBalance.Goal;
    public bool GiftReady { get; set; }
    public string? LastVisit { get; set; }
}

public class ReadLoyaltyCardHandler
{
    private readonly ICustomerRepository _customers;
    private readonly LoyaltyBalance _balance;

    public ReadLoyaltyCardHandler(ICustomerRepository customers, LoyaltyBalance balance)
    {
        _customers = customers;
        _balance = balance;
    }

    public async Task<PublicLoyaltyCardDto?> ReadAsync(string? rawPhone)
    {
        var digits = Messaging.PhoneDigits.Normalize(rawPhone);
        var customer = await _customers.FindByPhoneDigitsAsync(digits);
        if (customer is null || customer.IsDeleted)
            return null;

        var view = await _balance.ForAsync(customer);
        return new PublicLoyaltyCardDto
        {
            Name = customer.FullName,
            Points = view.Points,
            GiftReady = view.GiftReady,
            LastVisit = view.LastVisit
        };
    }
}

public class RedeemLoyaltyGiftHandler
{
    private readonly ICustomerRepository _customers;
    private readonly LoyaltyBalance _balance;

    public RedeemLoyaltyGiftHandler(ICustomerRepository customers, LoyaltyBalance balance)
    {
        _customers = customers;
        _balance = balance;
    }

    public async Task<LoyaltyView> RedeemAsync(int customerId)
    {
        var customer = await _customers.GetByIdAsync(customerId)
            ?? throw new NotFoundException("Customer", customerId);
        var before = await _balance.ForAsync(customer);
        customer.RedeemGift(before.EarnedPercent);
        await _customers.UpdateAsync(customer);
        return await _balance.ForAsync(customer);
    }
}

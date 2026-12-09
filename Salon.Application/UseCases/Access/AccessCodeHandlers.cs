using System.Security.Cryptography;
using Salon.Application.Messaging;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Access;

public class IssueAccessCodeHandler
{
    private readonly ICustomerRepository _customers;
    private readonly IAccessCodeRepository _codes;
    private readonly IWhatsAppSender _whatsApp;
    private readonly WhatsAppSettings _settings;

    public IssueAccessCodeHandler(
        ICustomerRepository customers,
        IAccessCodeRepository codes,
        IWhatsAppSender whatsApp,
        WhatsAppSettings settings)
    {
        _customers = customers;
        _codes = codes;
        _whatsApp = whatsApp;
        _settings = settings;
    }

    /// <summary>
    /// Sends a code only when the phone belongs to a customer. Callers always show the same message.
    /// </summary>
    public async Task IssueAsync(string purpose, string? rawPhone)
    {
        var digits = PhoneDigits.Normalize(rawPhone);
        if (!PhoneDigits.IsPlausible(digits))
            return;

        var customer = await _customers.FindByPhoneDigitsAsync(digits);
        if (customer is null || customer.IsDeleted)
            return;

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var hash = AccessCodeHasher.Hash(_settings.CodePepper, purpose, digits, code);
        await _codes.InvalidateOpenAsync(purpose, digits);
        await _codes.AddAsync(new AccessCode(purpose, digits, hash, DateTime.UtcNow.AddMinutes(10)));

        try
        {
            await _whatsApp.SendCodeAsync(PhoneDigits.Normalize(customer.Phone), code);
        }
        catch
        {
            // The public response stays the same whether or not the number is on file.
        }
    }
}

public class VerifyAccessCodeHandler
{
    private readonly IAccessCodeRepository _codes;
    private readonly WhatsAppSettings _settings;

    public VerifyAccessCodeHandler(IAccessCodeRepository codes, WhatsAppSettings settings)
    {
        _codes = codes;
        _settings = settings;
    }

    public async Task<bool> TryConsumeAsync(string purpose, string? rawPhone, string? rawCode)
    {
        var digits = PhoneDigits.Normalize(rawPhone);
        var code = (rawCode ?? string.Empty).Trim();
        if (!PhoneDigits.IsPlausible(digits) || code.Length is < 4 or > 8)
            return false;

        var row = await _codes.LatestOpenAsync(purpose, digits);
        if (row is null)
            return false;

        var hash = AccessCodeHasher.Hash(_settings.CodePepper, purpose, digits, code);
        var ok = row.TryConsume(hash, DateTime.UtcNow);
        await _codes.SaveAsync();
        return ok;
    }
}

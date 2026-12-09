using System.Globalization;
using System.Security.Cryptography;
using Salon.Application.Messaging;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;
using Salon.Application.UseCases.Loyalty;

namespace Salon.Application.UseCases.Rewards;

public sealed record ShopOffer(int Id, string Name, string Description, int PointCost, bool HasImage);

public sealed record ShopOfferAdmin(
    int Id, string Name, string Description, int PointCost, bool IsActive, int SortOrder, bool HasImage);

public sealed record ShopRedemption(int Id, string OfferName, int PointCost, string Status, string CreatedAt);

public sealed record ShopSession(
    string Token, string Name, double Stars, bool GiftReady, IReadOnlyList<ShopRedemption> Redemptions);

public sealed record ShopRedemptionAdmin(
    int Id, string CustomerName, string OfferName, int PointCost, string Status, string CreatedAt);

public sealed record ShopDeleteResult(bool Removed, bool Deactivated);

public class RewardService
{
    public const string SessionExpired = "La sesión caducó. Entra de nuevo con el código.";
    public const string Unavailable = "Ese premio ya no está disponible.";

    private readonly IRewardRepository _rewards;
    private readonly ICustomerRepository _customers;
    private readonly LoyaltyBalance _balance;
    private readonly WhatsAppSettings _settings;

    public RewardService(
        IRewardRepository rewards,
        ICustomerRepository customers,
        LoyaltyBalance balance,
        WhatsAppSettings settings)
    {
        _rewards = rewards;
        _customers = customers;
        _balance = balance;
        _settings = settings;
    }

    public async Task<IReadOnlyList<ShopOffer>> PublicCatalogAsync()
    {
        var offers = await _rewards.ListOffersAsync(activeOnly: true);
        return offers.Select(MapPublic).ToList();
    }

    public async Task<IReadOnlyList<ShopOfferAdmin>> AdminCatalogAsync()
    {
        var offers = await _rewards.ListOffersAsync(activeOnly: false);
        return offers.Select(MapAdmin).ToList();
    }

    public async Task<ShopOfferAdmin> CreateAsync(
        string? name, string? description, int pointCost, bool active, int sortOrder,
        string? imageFile, string? imageType)
    {
        var offer = new RewardOffer(name ?? "", description, pointCost, active, sortOrder);
        if (imageFile is not null && imageType is not null)
            offer.SetImage(imageFile, imageType);

        await _rewards.AddOfferAsync(offer);
        await _rewards.SaveAsync();
        return MapAdmin(offer);
    }

    public async Task<ShopOfferAdmin> UpdateAsync(
        int id, string? name, string? description, int pointCost, bool active, int sortOrder,
        string? imageFile, string? imageType, bool removeImage)
    {
        var offer = await _rewards.GetOfferAsync(id)
            ?? throw new NotFoundException("RewardOffer", id);

        offer.Apply(name ?? "", description, pointCost, active, sortOrder);
        if (removeImage)
            offer.ClearImage();
        if (imageFile is not null && imageType is not null)
            offer.SetImage(imageFile, imageType);

        await _rewards.SaveAsync();
        return MapAdmin(offer);
    }

    public async Task<(ShopDeleteResult Result, string? ImageFile)> DeleteAsync(int id)
    {
        var offer = await _rewards.GetOfferAsync(id)
            ?? throw new NotFoundException("RewardOffer", id);

        if (await _rewards.HasRedemptionsAsync(id))
        {
            offer.Apply(offer.Name, offer.Description, offer.PointCost, false, offer.SortOrder);
            await _rewards.SaveAsync();
            return (new ShopDeleteResult(false, true), null);
        }

        var file = offer.ImageFileName;
        _rewards.RemoveOffer(offer);
        await _rewards.SaveAsync();
        return (new ShopDeleteResult(true, false), file);
    }

    public async Task<(string? FileName, string? ContentType)?> ImageAsync(int id, bool publicOnly)
    {
        var offer = await _rewards.GetOfferAsync(id);
        if (offer is null || string.IsNullOrEmpty(offer.ImageFileName))
            return null;
        if (publicOnly && !offer.IsActive)
            return null;

        return (offer.ImageFileName, offer.ImageContentType);
    }

    public async Task<string?> PreviousImageAsync(int id)
    {
        var offer = await _rewards.GetOfferAsync(id);
        return offer?.ImageFileName;
    }

    public async Task<ShopSession?> OpenAsync(string? rawPhone)
    {
        var digits = PhoneDigits.Normalize(rawPhone);
        var customer = await _customers.FindByPhoneDigitsAsync(digits);
        if (customer is null || customer.IsDeleted)
            return null;

        await _rewards.DeleteExpiredSessionsAsync(DateTime.UtcNow);
        var token = Token();
        await _rewards.AddSessionAsync(new RewardSession(customer.Id, Hash(token), DateTime.UtcNow.AddMinutes(30)));
        await _rewards.SaveAsync();
        return await BuildAsync(customer, token);
    }

    public async Task<ShopSession?> ResumeAsync(string? rawToken)
    {
        var token = (rawToken ?? string.Empty).Trim();
        var session = await FindAsync(token);
        if (session is null)
            return null;

        var customer = await _customers.GetByIdAsync(session.CustomerId);
        if (customer is null || customer.IsDeleted)
            return null;

        session.Extend(DateTime.UtcNow.AddMinutes(30));
        await _rewards.SaveAsync();
        return await BuildAsync(customer, token);
    }

    public async Task<ShopSession> RedeemAsync(string? rawToken, int offerId)
    {
        var token = (rawToken ?? string.Empty).Trim();
        var session = await FindAsync(token)
            ?? throw new DomainException("Session expired.", SessionExpired);

        var offer = await _rewards.GetOfferAsync(offerId);
        if (offer is null || !offer.IsActive)
            throw new DomainException("Offer unavailable.", Unavailable);

        var customer = await _customers.GetByIdAsync(session.CustomerId)
            ?? throw new DomainException("Session expired.", SessionExpired);
        if (customer.IsDeleted)
            throw new DomainException("Session expired.", SessionExpired);

        var before = await _balance.ForAsync(customer);
        customer.SpendPoints(offer.PointCost * 100, before.EarnedPercent);
        _rewards.StageRedemption(new RewardRedemption(customer.Id, offer));
        session.Extend(DateTime.UtcNow.AddMinutes(30));
        await _customers.UpdateAsync(customer);
        return await BuildAsync(customer, token);
    }

    public async Task<IReadOnlyList<ShopRedemptionAdmin>> RecentAsync()
    {
        var rows = await _rewards.RecentAsync(80);
        return rows.Select(row => new ShopRedemptionAdmin(
            row.Id,
            row.CustomerName,
            row.OfferName,
            row.PointCost,
            Label(row.Status),
            Format(row.CreatedAt))).ToList();
    }

    public async Task DeliverAsync(int id)
    {
        var row = await _rewards.GetRedemptionAsync(id)
            ?? throw new NotFoundException("RewardRedemption", id);
        row.Deliver();
        await _rewards.SaveAsync();
    }

    public async Task CancelAsync(int id)
    {
        var row = await _rewards.GetRedemptionAsync(id)
            ?? throw new NotFoundException("RewardRedemption", id);
        var customer = await _customers.GetByIdAsync(row.CustomerId)
            ?? throw new NotFoundException("Customer", row.CustomerId);

        row.Cancel();
        customer.RefundPoints(row.PercentCost);
        await _customers.UpdateAsync(customer);
    }

    private async Task<ShopSession> BuildAsync(Customer customer, string token)
    {
        var view = await _balance.ForAsync(customer);
        var mine = await _rewards.ForCustomerAsync(customer.Id, 20);
        return new ShopSession(
            token,
            customer.FirstName,
            view.Stars,
            view.GiftReady,
            mine.Select(row => new ShopRedemption(
                row.Id, row.OfferName, row.PointCost, Label(row.Status), Format(row.CreatedAt))).ToList());
    }

    private Task<RewardSession?> FindAsync(string token)
    {
        if (token.Length is < 20 or > 80)
            return Task.FromResult<RewardSession?>(null);

        return _rewards.FindSessionAsync(Hash(token), DateTime.UtcNow);
    }

    private string Hash(string token)
        => AccessCodeHasher.Hash(_settings.CodePepper, "shop", "session", token);

    private static string Token()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static ShopOffer MapPublic(RewardOffer offer)
        => new(offer.Id, offer.Name, offer.Description, offer.PointCost, offer.ImageFileName is not null);

    private static ShopOfferAdmin MapAdmin(RewardOffer offer)
        => new(offer.Id, offer.Name, offer.Description, offer.PointCost, offer.IsActive, offer.SortOrder, offer.ImageFileName is not null);

    private static string Label(string status) => status switch
    {
        RewardRedemption.Delivered => "Entregado",
        RewardRedemption.Cancelled => "Cancelado",
        _ => "Pendiente"
    };

    private static string Format(DateTime utc)
        => utc.ToLocalTime().ToString("d MMM yyyy HH:mm", CultureInfo.GetCultureInfo("es-ES"));
}

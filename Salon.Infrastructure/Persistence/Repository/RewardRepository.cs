using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Repositories;

public class RewardRepository : IRewardRepository
{
    private readonly SalonDbContext _context;

    public RewardRepository(SalonDbContext context) => _context = context;

    public Task<List<RewardOffer>> ListOffersAsync(bool activeOnly)
        => _context.RewardOffers.AsNoTracking()
            .Where(o => !activeOnly || o.IsActive)
            .OrderBy(o => o.SortOrder)
            .ThenBy(o => o.Name)
            .ToListAsync();

    public Task<RewardOffer?> GetOfferAsync(int id)
        => _context.RewardOffers.FirstOrDefaultAsync(o => o.Id == id);

    public async Task AddOfferAsync(RewardOffer offer) => await _context.RewardOffers.AddAsync(offer);

    public Task<bool> HasRedemptionsAsync(int offerId)
        => _context.RewardRedemptions.AnyAsync(r => r.OfferId == offerId);

    public void RemoveOffer(RewardOffer offer) => _context.RewardOffers.Remove(offer);

    public void StageRedemption(RewardRedemption redemption) => _context.RewardRedemptions.Add(redemption);

    public Task<RewardRedemption?> GetRedemptionAsync(int id)
        => _context.RewardRedemptions.FirstOrDefaultAsync(r => r.Id == id);

    public Task<List<RewardRedemption>> ForCustomerAsync(int customerId, int take)
        => _context.RewardRedemptions.AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(take)
            .ToListAsync();

    public Task<List<RewardRedemptionListItem>> RecentAsync(int take)
        => (
            from redemption in _context.RewardRedemptions.AsNoTracking()
            join customer in _context.Customers.IgnoreQueryFilters() on redemption.CustomerId equals customer.Id
            orderby redemption.CreatedAt descending
            select new RewardRedemptionListItem(
                redemption.Id,
                customer.FirstName + " " + customer.LastName,
                redemption.OfferName,
                redemption.PointCost,
                redemption.Status,
                redemption.CreatedAt))
            .Take(take)
            .ToListAsync();

    public async Task AddSessionAsync(RewardSession session) => await _context.RewardSessions.AddAsync(session);

    public Task<RewardSession?> FindSessionAsync(string tokenHash, DateTime utcNow)
        => _context.RewardSessions.FirstOrDefaultAsync(s => s.TokenHash == tokenHash && s.ExpiresAt > utcNow);

    public Task DeleteExpiredSessionsAsync(DateTime utcNow)
        => _context.RewardSessions.Where(s => s.ExpiresAt <= utcNow).ExecuteDeleteAsync();

    public Task SaveAsync() => _context.SaveChangesAsync();
}

using Salon.Domain.Entities;

namespace Salon.Domain.Interfaces;

public sealed record RewardRedemptionListItem(
    int Id,
    string CustomerName,
    string OfferName,
    int PointCost,
    string Status,
    DateTime CreatedAt);

public interface IRewardRepository
{
    Task<List<RewardOffer>> ListOffersAsync(bool activeOnly);
    Task<RewardOffer?> GetOfferAsync(int id);
    Task AddOfferAsync(RewardOffer offer);
    Task<bool> HasRedemptionsAsync(int offerId);
    void RemoveOffer(RewardOffer offer);

    void StageRedemption(RewardRedemption redemption);
    Task<RewardRedemption?> GetRedemptionAsync(int id);
    Task<List<RewardRedemption>> ForCustomerAsync(int customerId, int take);
    Task<List<RewardRedemptionListItem>> RecentAsync(int take);

    Task AddSessionAsync(RewardSession session);
    Task<RewardSession?> FindSessionAsync(string tokenHash, DateTime utcNow);
    Task DeleteExpiredSessionsAsync(DateTime utcNow);
    Task SaveAsync();
}

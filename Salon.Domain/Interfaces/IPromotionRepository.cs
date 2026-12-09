using Salon.Domain.Entities;

namespace Salon.Domain.Interfaces;

public interface IPromotionRepository
{
    Task AddAsync(Promotion promotion);
    Task UpdateAsync(Promotion promotion);
    Task DeleteAsync(Promotion promotion);
    Task<Promotion?> GetAsync(int id);
    Task<IReadOnlyList<Promotion>> ListAsync();
    Task<IReadOnlyList<Promotion>> ListPublicAsync(DateTime today);
}

using Salon.Domain.Entities;

namespace Salon.Domain.Interfaces;

public interface ILookPostRepository
{
    Task AddAsync(LookPost post);
    Task<LookPost?> GetByIdAsync(int id);
    Task<IReadOnlyList<LookPost>> ListAsync(string? status);
    Task SaveAsync();
}

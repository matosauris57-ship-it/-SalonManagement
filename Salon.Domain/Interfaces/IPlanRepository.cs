using Salon.Domain.Entities;

namespace Salon.Domain.Interfaces;

public interface IPlanRepository
{
    Task<IReadOnlyList<Plan>> GetAllAsync();
    Task<Plan?> GetByIdAsync(int id);
    Task AddAsync(Plan plan);
    Task SaveAsync();
    Task DeleteAsync(Plan plan);
}

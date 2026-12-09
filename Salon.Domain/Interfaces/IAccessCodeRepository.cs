using Salon.Domain.Entities;

namespace Salon.Domain.Interfaces;

public interface IAccessCodeRepository
{
    Task AddAsync(AccessCode code);
    Task<AccessCode?> LatestOpenAsync(string purpose, string phoneDigits);
    Task InvalidateOpenAsync(string purpose, string phoneDigits);
    Task SaveAsync();
}

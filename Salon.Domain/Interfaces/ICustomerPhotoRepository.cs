using Salon.Domain.Entities;

namespace Salon.Domain.Interfaces;

public interface ICustomerPhotoRepository
{
    Task<IReadOnlyList<CustomerPhoto>> GetByCustomerIdAsync(int customerId);
    Task<CustomerPhoto?> GetByIdAsync(int id);
    Task AddAsync(CustomerPhoto photo);
    Task DeleteAsync(CustomerPhoto photo);
}

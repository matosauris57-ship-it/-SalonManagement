using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Repositories;

public class CustomerPhotoRepository : ICustomerPhotoRepository
{
    private readonly SalonDbContext _context;

    public CustomerPhotoRepository(SalonDbContext context) => _context = context;

    public async Task<IReadOnlyList<CustomerPhoto>> GetByCustomerIdAsync(int customerId)
    {
        return await _context.CustomerPhotos
            .AsNoTracking()
            .Where(p => p.CustomerId == customerId)
            .OrderByDescending(p => p.TakenOn)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<CustomerPhoto?> GetByIdAsync(int id)
    {
        return await _context.CustomerPhotos.FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task AddAsync(CustomerPhoto photo)
    {
        _context.CustomerPhotos.Add(photo);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(CustomerPhoto photo)
    {
        _context.CustomerPhotos.Remove(photo);
        await _context.SaveChangesAsync();
    }
}

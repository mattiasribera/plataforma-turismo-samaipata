using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class ItinerarioRepository : Repository<Itinerario>, IItinerarioRepository
{
    public ItinerarioRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Itinerario?> GetByIdWithItemsAsync(Guid id)
    {
        return await _dbSet
            .Include(i => i.Items.Where(item => !item.IsDeleted))
            .FirstOrDefaultAsync(i => i.Id == id);
    }

    public async Task<(List<Itinerario> Items, int TotalCount)> GetPagedAsync(int page, int pageSize)
    {
        var query = _dbSet.Where(i => !i.IsDeleted)
            .Include(i => i.Items.Where(item => !item.IsDeleted))
            .AsNoTracking();

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(i => i.Titulo)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return (items, total);
    }
}

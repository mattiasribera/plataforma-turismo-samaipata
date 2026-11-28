using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class PlanViajeRepository : Repository<PlanViaje>, IPlanViajeRepository
{
    public PlanViajeRepository(ApplicationDbContext context) : base(context) { }

    public async Task<PlanViaje?> GetByDeviceTokenWithItemsAsync(string deviceToken)
    {
        return await _dbSet
            .Include(p => p.Items.Where(i => !i.IsDeleted))
            .FirstOrDefaultAsync(p => p.DeviceToken == deviceToken && !p.IsDeleted);
    }
}

using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class PushSubscriptionRepository : Repository<PushSubscription>, IPushSubscriptionRepository
{
    public PushSubscriptionRepository(ApplicationDbContext context) : base(context) { }

    public async Task<PushSubscription?> GetByEndpointAsync(string endpoint)
    {
        return await _dbSet.AsNoTracking().FirstOrDefaultAsync(s => s.Endpoint == endpoint);
    }

    public async Task<int> CountActiveAsync()
    {
        return await _dbSet.AsNoTracking().CountAsync(s => s.Activo);
    }

    public async Task<int> CountFailedAsync()
    {
        return await _dbSet.AsNoTracking().CountAsync(s => s.EnviosFallidos > 0);
    }
}

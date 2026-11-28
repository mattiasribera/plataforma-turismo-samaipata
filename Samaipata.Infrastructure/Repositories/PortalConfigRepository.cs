using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class PortalConfigRepository : Repository<PortalConfig>, IPortalConfigRepository
{
    public PortalConfigRepository(ApplicationDbContext context) : base(context) { }

    public async Task<PortalConfig?> GetSingletonAsync()
    {
        return await _dbSet.FirstOrDefaultAsync();
    }
}

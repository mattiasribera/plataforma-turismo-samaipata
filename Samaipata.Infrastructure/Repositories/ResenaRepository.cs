using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class ResenaRepository : Repository<Resena>, IResenaRepository
{
    public ResenaRepository(ApplicationDbContext context) : base(context)
    {
    }
}

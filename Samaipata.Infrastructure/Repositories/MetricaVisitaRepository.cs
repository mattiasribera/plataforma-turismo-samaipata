using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="IMetricaVisitaRepository"/>.</summary>
public class MetricaVisitaRepository : Repository<MetricaVisita>, IMetricaVisitaRepository
{
    public MetricaVisitaRepository(ApplicationDbContext context) : base(context) { }
}

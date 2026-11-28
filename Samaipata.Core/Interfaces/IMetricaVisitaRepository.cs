using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

/// <summary>Persistence port for web interaction metrics (write side; the dashboard reads them directly).</summary>
public interface IMetricaVisitaRepository : IRepository<MetricaVisita>
{
}

using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public interface IIncidenteRepository
{
    Task<List<IncidenteCarretera>> GetAllAsync();
    Task<List<IncidenteCarretera>> GetFilteredAsync(int? nivelMin, string? ruta);
    Task<IncidenteCarretera?> GetByIdAsync(int id);
    void Add(IncidenteCarretera incidente);
    void Remove(IncidenteCarretera incidente);
    Task SaveChangesAsync();
}

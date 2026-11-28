using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public interface IAlertaRepository
{
    Task<List<AlertaLocal>> GetActivasAsync();
    Task<List<AlertaLocal>> GetAllAsync();
    Task<AlertaLocal?> GetByIdAsync(Guid id);
    void Add(AlertaLocal alerta);
    Task SaveChangesAsync();
}

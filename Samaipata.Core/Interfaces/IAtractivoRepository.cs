using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public interface IAtractivoRepository : IRepository<Atractivo>
{
    Task<Atractivo?> GetBySlugAsync(string slug);
    Task<Atractivo?> GetByIdWithIncludesAsync(Guid id);
    Task<IEnumerable<Atractivo>> GetAllWithIncludesAsync();
    Task<IEnumerable<Atractivo>> SearchAsync(string query, Guid? categoriaId = null, Guid? ubicacionId = null);
    Task<(IEnumerable<Atractivo> Items, int TotalCount)> SearchPagedAsync(
        string query, Guid? categoriaId, int page, int pageSize);
    Task<IEnumerable<Atractivo>> GetByCategoriaAsync(Guid categoriaId);
    Task<IEnumerable<Atractivo>> GetByUbicacionAsync(Guid ubicacionId);
    Task<int> CountByCategoriaAsync(Guid categoriaId);
    Task AddImageAsync(Guid atractivoId, AtractivoImagen imagen, CancellationToken ct = default);
}

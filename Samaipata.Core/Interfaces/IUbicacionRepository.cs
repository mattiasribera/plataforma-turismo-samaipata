using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public record UbicacionWithCount(Ubicacion Ubicacion, int AtractivosCount, int ServiciosCount);

public interface IUbicacionRepository : IRepository<Ubicacion>
{
    Task<Ubicacion?> GetByNombreAsync(string nombre);
    Task<List<UbicacionWithCount>> GetAllWithCountsAsync();
}

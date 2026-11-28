using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public record EtiquetaWithCount(Etiqueta Etiqueta, int AtractivosCount);

public interface IEtiquetaRepository : IRepository<Etiqueta>
{
    Task<Etiqueta?> GetByNombreAsync(string nombre);
    Task<List<EtiquetaWithCount>> GetAllWithAtractivosCountAsync();
}

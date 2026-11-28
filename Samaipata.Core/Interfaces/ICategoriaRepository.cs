using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public record CategoriaWithCount(Categoria Categoria, int AtractivosCount);

public interface ICategoriaRepository : IRepository<Categoria>
{
    Task<Categoria?> GetByNombreAsync(string nombre);
    Task<Categoria?> GetBySlugAsync(string slug);
    Task<List<CategoriaWithCount>> GetAllWithAtractivosCountAsync();
}

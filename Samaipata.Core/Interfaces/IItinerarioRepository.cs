using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public interface IItinerarioRepository : IRepository<Itinerario>
{
    Task<Itinerario?> GetByIdWithItemsAsync(Guid id);
    Task<(List<Itinerario> Items, int TotalCount)> GetPagedAsync(int page, int pageSize);
}

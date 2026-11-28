using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public interface INoticiaRepository : IRepository<Noticia>
{
    Task<Noticia?> GetBySlugAsync(string slug);
    Task<bool> AnyBySlugAsync(string slug);
    Task<(List<Noticia> Items, int TotalCount)> GetPagedAsync(EstadoNoticia? estado, int page, int pageSize);
    Task<(List<Noticia> Items, int TotalCount)> GetPublicasPagedAsync(int page, int pageSize);
}

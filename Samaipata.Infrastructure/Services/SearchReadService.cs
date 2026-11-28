using Microsoft.EntityFrameworkCore;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;

namespace Samaipata.Infrastructure.Services;

/// <summary>PostgreSQL implementation of the public search matching (ILIKE; '%' and '_' in the query match literally).</summary>
public class SearchReadService : ISearchReadService
{
    private readonly ApplicationDbContext _context;

    public SearchReadService(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<SearchHit>> FindAtractivosAsync(string query)
    {
        var searchTerm = LikePattern.Contains(query);
        return _context.Atractivos
            .AsNoTracking()
            .Where(a => a.EsActivo && !a.IsDeleted &&
                ((a.Nombre != null && EF.Functions.ILike(a.Nombre, searchTerm, LikePattern.EscapeCharacter)) ||
                 (a.Descripcion != null && EF.Functions.ILike(a.Descripcion, searchTerm, LikePattern.EscapeCharacter))))
            .Select(a => new SearchHit(a.Id, a.Nombre, a.Descripcion, a.Slug))
            .ToListAsync();
    }

    public Task<List<SearchHit>> FindServiciosAsync(string query)
    {
        var searchTerm = LikePattern.Contains(query);
        return _context.Servicios
            .AsNoTracking()
            .Where(s => s.EsActivo && !s.IsDeleted &&
                ((s.Nombre != null && EF.Functions.ILike(s.Nombre, searchTerm, LikePattern.EscapeCharacter)) ||
                 (s.Descripcion != null && EF.Functions.ILike(s.Descripcion, searchTerm, LikePattern.EscapeCharacter))))
            .Select(s => new SearchHit(s.Id, s.Nombre, s.Descripcion, s.Slug))
            .ToListAsync();
    }
}

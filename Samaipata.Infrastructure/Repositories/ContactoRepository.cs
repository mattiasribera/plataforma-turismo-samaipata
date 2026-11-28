using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="IContactoRepository"/>.</summary>
public class ContactoRepository : Repository<Contacto>, IContactoRepository
{
    public ContactoRepository(ApplicationDbContext context) : base(context) { }

    /// <inheritdoc />
    public async Task<(List<Contacto> Items, int TotalCount)> GetPagedAsync(string? search, int page, int pageSize)
    {
        var query = _dbSet.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.Nombre.ToLower().Contains(term) ||
                c.Email.ToLower().Contains(term) ||
                (c.Telefono != null && c.Telefono.Contains(term)));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }
}

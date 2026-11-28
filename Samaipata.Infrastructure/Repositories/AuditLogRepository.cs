using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Interfaces;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Repositories;

public class AuditLogRepository : Repository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <inheritdoc />
    public async Task<(List<AuditLog> Items, int TotalCount)> GetActividadPagedAsync(
        string? usuarioEmail, string? accion, string? entidad, int page, int pageSize)
    {
        var queryable = _dbSet
            .AsNoTracking()
            .OrderByDescending(l => l.Fecha)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(usuarioEmail))
        {
            queryable = queryable.Where(l => l.Email != null &&
                l.Email.ToLower().Contains(usuarioEmail.ToLower()));
        }

        if (!string.IsNullOrWhiteSpace(accion))
        {
            queryable = queryable.Where(l => l.Accion == accion);
        }

        if (!string.IsNullOrWhiteSpace(entidad))
        {
            queryable = queryable.Where(l => l.Entidad.ToLower().Contains(entidad.ToLower()));
        }

        return await PageAsync(queryable, page, pageSize);
    }

    /// <inheritdoc />
    public async Task<(List<AuditLog> Items, int TotalCount)> GetAccesosPagedAsync(
        string? email, bool soloFallidos, bool soloExitos, int page, int pageSize)
    {
        var queryable = _dbSet
            .AsNoTracking()
            .OrderByDescending(l => l.Fecha)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(email))
        {
            queryable = queryable.Where(l => l.EmailIntentado != null &&
                l.EmailIntentado.ToLower().Contains(email.ToLower()));
        }

        if (soloFallidos)
        {
            queryable = queryable.Where(l => l.Resultado == "Fallido");
        }

        if (soloExitos)
        {
            queryable = queryable.Where(l => l.Resultado == "Exito");
        }

        return await PageAsync(queryable, page, pageSize);
    }

    private static async Task<(List<AuditLog> Items, int TotalCount)> PageAsync(
        IQueryable<AuditLog> queryable, int page, int pageSize)
    {
        var total = await queryable.CountAsync();
        var items = await queryable
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return (items, total);
    }
}

using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="IEstadoCarreteraRepository"/>.</summary>
public class EstadoCarreteraRepository : IEstadoCarreteraRepository
{
    private readonly ApplicationDbContext _context;

    public EstadoCarreteraRepository(ApplicationDbContext context) => _context = context;

    /// <inheritdoc />
    public async Task<EstadoCarretera> GetOrCreateAsync()
    {
        var estado = await _context.EstadoCarretera.FirstOrDefaultAsync();

        if (estado == null)
        {
            try
            {
                estado = new EstadoCarretera { Id = 1, NivelAlerta = NivelAlerta.Libre };
                _context.EstadoCarretera.Add(estado);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _context.ChangeTracker.Clear();
                estado = await _context.EstadoCarretera.FirstOrDefaultAsync()
                         ?? new EstadoCarretera { Id = 1, NivelAlerta = NivelAlerta.Libre };
            }
        }

        return estado;
    }
}

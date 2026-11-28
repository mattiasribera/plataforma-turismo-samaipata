using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

/// <summary>
/// Persistence port for the single published road status row (<see cref="EstadoCarretera"/>, Id 1).
/// It does not extend <see cref="IRepository{T}"/>: there is exactly one row, keyed by an <c>int</c>.
/// </summary>
public interface IEstadoCarreteraRepository
{
    /// <summary>
    /// Returns the tracked status row. When the table is empty it inserts and saves the default row
    /// (Id 1, <see cref="NivelAlerta.Libre"/>); if that insert loses a race it re-reads the row, falling back to an
    /// untracked default. Reads therefore may write once on an empty database.
    /// </summary>
    Task<EstadoCarretera> GetOrCreateAsync();
}

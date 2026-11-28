using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public interface IPuntoReferenciaRepository
{
    Task<List<PuntoReferenciaAbc>> GetAllAsync();
}

using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

public class RegistrarInteraccionHandler : IRequestHandler<RegistrarInteraccionCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public RegistrarInteraccionHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(RegistrarInteraccionCommand request, CancellationToken ct)
    {
        if (!await EntidadExisteAsync(request.EntidadId, request.TipoEntidad))
        {
            return false;
        }

        await _uow.MetricasVisita.AddAsync(new MetricaVisita
        {
            Id = Guid.NewGuid(),
            EntidadId = request.EntidadId,
            Tipo = request.TipoEntidad,
            Accion = request.Accion,
            CreatedAt = DateTime.UtcNow,
        });
        await _uow.SaveChangesAsync(ct);

        return true;
    }

    // The global query filter hides IsDeleted rows; DeletedAt is checked too because some deletes only stamp it.
    private async Task<bool> EntidadExisteAsync(Guid id, string tipo) => tipo switch
    {
        TelemetriaValores.TipoServicio =>
            await _uow.Servicios.CountAsync(s => s.Id == id && s.DeletedAt == null) > 0,
        TelemetriaValores.TipoAtractivo =>
            await _uow.Atractivos.CountAsync(a => a.Id == id && a.DeletedAt == null) > 0,
        _ => false,
    };
}

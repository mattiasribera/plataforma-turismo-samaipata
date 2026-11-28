using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

public class SubscribePushHandler : IRequestHandler<SubscribePushCommand>
{
    private readonly IUnitOfWork _uow;

    public SubscribePushHandler(IUnitOfWork uow) => _uow = uow;

    public async Task Handle(SubscribePushCommand request, CancellationToken ct)
    {
        var existing = await _uow.PushSubscriptions.GetByEndpointAsync(request.Endpoint);

        if (existing != null)
        {
            existing.P256DH = request.P256DH;
            existing.Auth = request.Auth;
            existing.ZonaPreferida = request.ZonaPreferida;
            existing.Activo = true;
            existing.EnviosFallidos = 0;
        }
        else
        {
            await _uow.PushSubscriptions.AddAsync(new PushSubscription
            {
                Endpoint = request.Endpoint,
                P256DH = request.P256DH,
                Auth = request.Auth,
                ZonaPreferida = request.ZonaPreferida,
            });
        }

        await _uow.SaveChangesAsync(ct);
    }
}

public class UnsubscribePushHandler : IRequestHandler<UnsubscribePushCommand>
{
    private readonly IUnitOfWork _uow;

    public UnsubscribePushHandler(IUnitOfWork uow) => _uow = uow;

    public async Task Handle(UnsubscribePushCommand request, CancellationToken ct)
    {
        var sub = await _uow.PushSubscriptions.GetByEndpointAsync(request.Endpoint);
        if (sub != null)
        {
            sub.Activo = false;
            await _uow.SaveChangesAsync(ct);
        }
    }
}

public class GetPushStatsHandler : IRequestHandler<GetPushStatsQuery, PushStatsResult>
{
    private readonly IUnitOfWork _uow;

    public GetPushStatsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PushStatsResult> Handle(GetPushStatsQuery request, CancellationToken ct)
    {
        var total = await _uow.PushSubscriptions.CountAsync();
        var activos = await _uow.PushSubscriptions.CountActiveAsync();
        var fallidos = await _uow.PushSubscriptions.CountFailedAsync();

        var allSubs = await _uow.PushSubscriptions.FindAsync(_ => true);

        return new PushStatsResult
        {
            Total = total,
            Activos = activos,
            Fallidos = fallidos,
            UltimosLogs = new List<PushLogEntry>()
        };
    }
}

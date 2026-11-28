using Samaipata.Application.DTOs;

namespace Samaipata.Application.Interfaces;

/// <summary>
/// Cache of the flat road status served by the legacy <c>GET api/carretera</c>. Distributed (Redis when configured,
/// otherwise in-memory) and JSON-serialized; removed by both road status writes.
/// </summary>
public interface IEstadoCarreteraCache
{
    /// <summary>Returns the cached status, or null when absent.</summary>
    Task<EstadoCarreteraDto?> GetAsync();

    /// <summary>Caches the status with an absolute expiration relative to now.</summary>
    Task SetAsync(EstadoCarreteraDto value, TimeSpan absoluteExpiration);

    /// <summary>Drops the cached status so the next read reloads it.</summary>
    Task RemoveAsync();
}

/// <summary>
/// Process-local cache of the public road summary (<c>GET api/v1/carretera/summary</c>). Its entry is also removed by
/// the <c>CarreteraCacheInvalidatedNotification</c> handler, so the key must stay the notification's default key.
/// </summary>
public interface ICarreteraSummaryCache
{
    /// <summary>Returns the cached summary when present.</summary>
    bool TryGet(out CarreteraSummaryDto? value);

    /// <summary>Caches the summary with an absolute expiration relative to now.</summary>
    void Set(CarreteraSummaryDto value, TimeSpan absoluteExpiration);
}

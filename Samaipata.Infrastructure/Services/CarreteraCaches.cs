using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Application.Notifications;

namespace Samaipata.Infrastructure.Services;

/// <summary>
/// <see cref="IDistributedCache"/> implementation of <see cref="IEstadoCarreteraCache"/> (key <c>estado_carretera</c>,
/// default <see cref="JsonSerializer"/> options, as the former CarreteraService).
/// </summary>
public class EstadoCarreteraCache : IEstadoCarreteraCache
{
    private const string CacheKey = "estado_carretera";

    private readonly IDistributedCache _cache;

    public EstadoCarreteraCache(IDistributedCache cache) => _cache = cache;

    /// <inheritdoc />
    public async Task<EstadoCarreteraDto?> GetAsync()
    {
        var cached = await _cache.GetStringAsync(CacheKey);
        return string.IsNullOrEmpty(cached) ? null : JsonSerializer.Deserialize<EstadoCarreteraDto>(cached)!;
    }

    /// <inheritdoc />
    public Task SetAsync(EstadoCarreteraDto value, TimeSpan absoluteExpiration) =>
        _cache.SetStringAsync(CacheKey, JsonSerializer.Serialize(value),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = absoluteExpiration });

    /// <inheritdoc />
    public Task RemoveAsync() => _cache.RemoveAsync(CacheKey);
}

/// <summary>
/// Process-local <see cref="IMemoryCache"/> implementation of <see cref="ICarreteraSummaryCache"/>. Uses the default
/// key of <see cref="CarreteraCacheInvalidatedNotification"/> (<c>carretera-summary</c>) so the notification handler
/// keeps invalidating it after manual and ABC updates.
/// </summary>
public class CarreteraSummaryCache : ICarreteraSummaryCache
{
    private static readonly string CacheKey = new CarreteraCacheInvalidatedNotification().CacheKey;

    private readonly IMemoryCache _cache;

    public CarreteraSummaryCache(IMemoryCache cache) => _cache = cache;

    /// <inheritdoc />
    public bool TryGet(out CarreteraSummaryDto? value) => _cache.TryGetValue(CacheKey, out value);

    /// <inheritdoc />
    public void Set(CarreteraSummaryDto value, TimeSpan absoluteExpiration) => _cache.Set(CacheKey, value, absoluteExpiration);
}

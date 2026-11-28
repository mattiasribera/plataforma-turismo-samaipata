using Microsoft.Extensions.Caching.Memory;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;

namespace Samaipata.Infrastructure.Services;

/// <summary>
/// Process-local <see cref="IMemoryCache"/> implementation of <see cref="IEmergencyContactsCache"/>. The cached
/// response object is returned as-is (no serialization round-trip), so <c>LastUpdated</c> stays stable while cached.
/// </summary>
public class EmergencyContactsCache : IEmergencyContactsCache
{
    private const string CacheKey = "contactos_emergencia";

    private readonly IMemoryCache _cache;

    public EmergencyContactsCache(IMemoryCache cache) => _cache = cache;

    /// <inheritdoc />
    public bool TryGet(out EmergenciaResponseDto? value) => _cache.TryGetValue(CacheKey, out value);

    /// <inheritdoc />
    public void Set(EmergenciaResponseDto value, TimeSpan absoluteExpiration)
    {
        var options = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(absoluteExpiration)
            .SetPriority(CacheItemPriority.High);

        _cache.Set(CacheKey, value, options);
    }

    /// <inheritdoc />
    public void Invalidate() => _cache.Remove(CacheKey);
}

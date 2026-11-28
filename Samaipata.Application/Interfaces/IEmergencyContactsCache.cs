using Samaipata.Application.DTOs;

namespace Samaipata.Application.Interfaces;

/// <summary>Process-local cache of the grouped emergency contacts response.</summary>
public interface IEmergencyContactsCache
{
    /// <summary>Returns the cached response when present.</summary>
    bool TryGet(out EmergenciaResponseDto? value);

    /// <summary>Caches the response with an absolute expiration.</summary>
    void Set(EmergenciaResponseDto value, TimeSpan absoluteExpiration);

    /// <summary>Drops the cached response so the next read reloads it.</summary>
    void Invalidate();
}

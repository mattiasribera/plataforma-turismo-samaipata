using Samaipata.Core.Entities;

namespace Samaipata.Application.Interfaces;

/// <summary>Read port for the offline bundle. Returns untracked entities with the navigations the bundle maps.</summary>
public interface IOfflineBundleReader
{
    /// <summary>
    /// Active, not deleted atractivos with Ubicacion, Categoria, Imagenes and Etiquetas. When
    /// <paramref name="zonaLower"/> is not null, only those whose name or location name contains it (lowercase match).
    /// </summary>
    Task<List<Atractivo>> GetAtractivosAsync(string? zonaLower);

    /// <summary>Active, not deleted servicios with Ubicacion, Categoria and Imagenes, filtered like atractivos.</summary>
    Task<List<Servicio>> GetServiciosAsync(string? zonaLower);

    /// <summary>
    /// Active, current alerts (no end date or ending in the future), most severe and newest first. When
    /// <paramref name="zonaLower"/> is not null, only alerts whose zonaAfectada contains it (lowercase match) plus
    /// global alerts (no zonaAfectada), which apply to every zone.
    /// </summary>
    Task<List<AlertaLocal>> GetAlertasActivasAsync(string? zonaLower);
}

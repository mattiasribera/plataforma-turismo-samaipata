using System.Text.Json;

namespace Samaipata.Application.DTOs;

// JSON contract of GET /api/offline/bundle/{zona}. OfflineAtractivoDto mirrors the former API AtractivoReadDto
// (same property names and order); the servicios use the shared ServicioReadDto of the Servicios endpoints.

/// <summary>Data bundle for offline use on mobile devices.</summary>
public class OfflineBundleDto
{
    public string Zona { get; set; } = string.Empty;
    public DateTime GeneradoEn { get; set; } = DateTime.UtcNow;
    public int Version { get; set; } = 1;
    public List<OfflineAtractivoDto> Atractivos { get; set; } = new();
    public List<ServicioReadDto> Servicios { get; set; } = new();
    public List<Commands.AlertaReadDto> Alertas { get; set; } = new();

    /// <summary>Image URLs for the Service Worker precache.</summary>
    public List<string> ImagenesPrecache { get; set; } = new();
}

public class OfflineAtractivoDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? DescripcionLarga { get; set; }
    public List<ImagenReadDto> Imagenes { get; set; } = new();

    // Flat image fields kept for frontend compatibility (never filled by the bundle)
    public string ImagenUrl { get; set; } = string.Empty;
    public List<string> Galeria { get; set; } = new();

    public UbicacionReadDto? Ubicacion { get; set; }
    public CategoriaReadDto? Categoria { get; set; }

    public Guid? CategoriaId { get; set; }
    public Guid? UbicacionId { get; set; }

    public string? Direccion { get; set; }
    public string? WhatsApp { get; set; }

    public List<string>? AtractivoEtiquetas { get; set; }

    public decimal? PrecioAproximado { get; set; }
    public string? Dificultad { get; set; }
    public bool EsPatrimonio { get; set; }
    public bool EsDestacado { get; set; }
    public bool EsActivo { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public string? MejorEpoca { get; set; }
    public string? NotaCierre { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? DiasAbiertoJsonRaw { get; set; }

    public List<string>? DiasAbiertoDeserializado
    {
        get
        {
            if (string.IsNullOrWhiteSpace(DiasAbiertoJsonRaw)) return null;
            try
            {
                return JsonSerializer.Deserialize<List<string>>(DiasAbiertoJsonRaw);
            }
            catch
            {
                return null;
            }
        }
    }
}

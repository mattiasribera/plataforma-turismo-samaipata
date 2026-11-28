using System.Text.Json.Serialization;

namespace Samaipata.Application.DTOs;

public class AbcTramoDto
{
    [JsonPropertyName("ruta")]
    public string? Ruta { get; set; }

    [JsonPropertyName("tramo")]
    public string? Tramo { get; set; }

    [JsonPropertyName("departamento")]
    public string? Departamento { get; set; }

    [JsonPropertyName("inicio_seccion")]
    public string? InicioSeccion { get; set; }

    [JsonPropertyName("fin_seccion")]
    public string? FinSeccion { get; set; }

    [JsonPropertyName("descr_sector")]
    public string? DescripcionSector { get; set; }

    [JsonPropertyName("estado")]
    public AbcEstadoDto? Estado { get; set; }

    [JsonPropertyName("evento")]
    public AbcEventoDto? Evento { get; set; }
}

public class AbcEstadoDto
{
    [JsonPropertyName("codigo_estado")]
    public string? CodigoEstado { get; set; }

    [JsonPropertyName("descripcion_estado")]
    public string? DescripcionEstado { get; set; }
}

public class AbcEventoDto
{
    [JsonPropertyName("descripcion_evento")]
    public string? DescripcionEvento { get; set; }
}

public class AbcSyncResult
{
    public int TotalRecibidos { get; set; }
    public int Nuevos { get; set; }
    public int Actualizados { get; set; }
    public int SinCambios { get; set; }
    public int Errores { get; set; }
    public DateTime FechaSincronizacion { get; set; } = DateTime.UtcNow;
    public List<string> ErroresDetalle { get; set; } = new();
}

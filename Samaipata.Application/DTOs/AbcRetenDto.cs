using System.Text.Json.Serialization;

namespace Samaipata.Application.DTOs;

public class AbcRetenDto
{
    [JsonPropertyName("id_reten")]
    public int IdReten { get; set; }

    [JsonPropertyName("departamento")]
    public string? Departamento { get; set; }

    [JsonPropertyName("reten")]
    public string? Reten { get; set; }

    [JsonPropertyName("tramo")]
    public string? Tramo { get; set; }

    [JsonPropertyName("ruta")]
    public string? Ruta { get; set; }

    [JsonPropertyName("vigente")]
    public int? Vigente { get; set; }

    [JsonPropertyName("latitud")]
    public string? Latitud { get; set; }

    [JsonPropertyName("longitud")]
    public string? Longitud { get; set; }

    [JsonPropertyName("foto")]
    public string? Foto { get; set; }
}

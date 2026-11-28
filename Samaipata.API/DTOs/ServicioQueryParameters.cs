using Samaipata.API.DTOs.Common;

namespace Samaipata.API.DTOs;

public class ServicioQueryParameters : QueryParameters
{
    public bool? Destacados { get; set; }
    public string? Categoria { get; set; }
    public string? Subcategoria { get; set; }
}

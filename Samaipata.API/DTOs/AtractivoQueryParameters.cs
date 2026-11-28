using Samaipata.API.DTOs.Common;

namespace Samaipata.API.DTOs;

public class AtractivoQueryParameters : QueryParameters
{
    public bool? Destacados { get; set; }
    public string? Categoria { get; set; }
}

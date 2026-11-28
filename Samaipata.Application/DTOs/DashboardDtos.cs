namespace Samaipata.Application.DTOs;

public class DashboardStatsDto
{
    public int TotalAtractivos { get; set; }
    public int TotalServicios { get; set; }
    public int TotalDatosUtiles { get; set; }
    public int TotalCategorias { get; set; }
    public int TotalUbicaciones { get; set; }
    public int TotalUsuarios { get; set; }
    public int AtractivosActivos { get; set; }
    public int AtractivosDestacados { get; set; }
    public int ServiciosActivos { get; set; }
    public int ServiciosDestacados { get; set; }
    public int VisitasTotales { get; set; }
    public string InteresDestacado { get; set; } = string.Empty;
    public List<TopAtractivoDto> TopAtractivos { get; set; } = new();
    public List<VisitasPorCategoriaDto> VisitasPorCategoria { get; set; } = new();
    public List<UltimaEdicionDto> UltimasEdiciones { get; set; } = new();
    public List<CategoriaPorTipoDto> CategoriasPorTipo { get; set; } = new();
    public int DerivacionesMesActual { get; set; }
    public int DerivacionesMesAnterior { get; set; }
    public double VariacionPorcentual { get; set; }
    public List<EntidadRankingDto> TopAtractivosTelemetria { get; set; } = new();
    public List<EntidadRankingDto> TopServiciosTelemetria { get; set; } = new();
    public int TotalWhatsApp { get; set; }
    public int TotalLlamadas { get; set; }
}

public class TopAtractivoDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public CategoriaNombreDto Categoria { get; set; } = new();
    public int VisitasCount { get; set; }
}

public class CategoriaNombreDto
{
    public string Nombre { get; set; } = string.Empty;
}

public class VisitasPorCategoriaDto
{
    public string Nombre { get; set; } = string.Empty;
    public int Visitas { get; set; }
}

public class UltimaEdicionDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
}

public class CategoriaPorTipoDto
{
    public string Tipo { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class EntidadRankingDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int TotalInteracciones { get; set; }
}

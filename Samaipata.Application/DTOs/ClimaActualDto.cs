namespace Samaipata.Application.DTOs;

public class ClimaActualDto
{
    public double Temperatura { get; set; }
    public string Condicion { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Icono { get; set; } = string.Empty;
    public double ProbabilidadLluvia { get; set; }
    public double Viento { get; set; }
    public int Humedad { get; set; }
    public double SensacionTermica { get; set; }
    public DateTime UltimaActualizacion { get; set; }
    public string Ciudad { get; set; } = "Samaipata";
}

public class PronosticoDiaDto
{
    public DateTime Fecha { get; set; }
    public double TempMin { get; set; }
    public double TempMax { get; set; }
    public string Condicion { get; set; } = string.Empty;
    public string Icono { get; set; } = string.Empty;
    public double ProbabilidadLluvia { get; set; }
    public string DiaSemana => Fecha.ToString("dddd", new System.Globalization.CultureInfo("es-ES"));
}

public class ClimaExtendidoDto
{
    public ClimaActualDto Actual { get; set; } = new();
    public List<PronosticoDiaDto> Pronostico3Dias { get; set; } = new();
}

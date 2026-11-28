namespace Samaipata.API.DTOs;

public class GoogleMapsScraperDto
{
    public string Url { get; set; } = string.Empty;
}

public class GoogleMapsScraperResultDto
{
    public string Nombre { get; set; } = string.Empty;
    public double Latitud { get; set; }
    public double Longitud { get; set; }
}

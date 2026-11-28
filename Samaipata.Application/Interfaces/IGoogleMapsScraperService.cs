namespace Samaipata.Application.Interfaces;

public interface IGoogleMapsScraperService
{
    Task<GoogleMapsScraperResult> ScrapeAsync(string url);
}

public class GoogleMapsScraperResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public string? Nombre { get; set; }
    public double Latitud { get; set; }
    public double Longitud { get; set; }
}

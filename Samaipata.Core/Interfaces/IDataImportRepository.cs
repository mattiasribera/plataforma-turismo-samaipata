namespace Samaipata.Core.Interfaces;

public interface IDataImportRepository
{
    Task<HealthResult> GetHealthAsync();
    Task<ImportResult> NuclearResetAsync();
    Task<ImportResult> SetupInitialDataAsync();
    Task<ImportResult> SetupServicesDataAsync();
}

public class HealthResult
{
    public int TotalAtractivos { get; set; }
    public int TotalServicios { get; set; }
    public string DatabaseStatus { get; set; } = "Online";
    public DateTime Timestamp { get; set; }
    public List<object> Routes { get; set; } = new();
}

public class ImportResult
{
    public bool Success { get; set; }
    public List<string> Logs { get; set; } = new();
    public List<string>? Slugs { get; set; }
    public string? ErrorMessage { get; set; }
}

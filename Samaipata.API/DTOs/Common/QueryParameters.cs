namespace Samaipata.API.DTOs.Common;

public class QueryParameters
{
    private const int MaxPageSize = 50;
    private int _pageSize = 10;

    public int Page { get; set; } = 1;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = (value > MaxPageSize) ? MaxPageSize : value;
    }

    public string SortBy { get; set; } = "Nombre";
    public string SortDirection { get; set; } = "Asc"; // "Asc" or "Desc"

    public string? Search { get; set; }

    // Helper para verificar orden descendente
    public bool IsDescending => SortDirection.Equals("Desc", StringComparison.OrdinalIgnoreCase);
}

namespace Samaipata.Application.DTOs;

public class SearchResponse
{
    public List<SearchAsset> Assets { get; set; } = new();
    public int TotalCount { get; set; }
    public string? NextCursor { get; set; }
}

public class SearchAsset
{
    public string PublicId { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? Format { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public long? Bytes { get; set; }
    public DateTime? CreatedAt { get; set; }
    public List<string> Tags { get; set; } = new();
}

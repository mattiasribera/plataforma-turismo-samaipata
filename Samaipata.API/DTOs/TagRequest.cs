namespace Samaipata.API.DTOs;

public class TagRequest
{
    public string PublicId { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
}

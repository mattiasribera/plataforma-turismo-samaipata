namespace Samaipata.API.DTOs;

public class ApiError
{
    public required string Code { get; set; }
    public required string Message { get; set; }
    public string? Details { get; set; }
}

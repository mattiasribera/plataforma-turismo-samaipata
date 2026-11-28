namespace Samaipata.Application.DTOs;

/// <summary>
/// Contact item as consumed by the admin panel (ContactoItem in useContactos.ts).
/// </summary>
public class ContactoListItemDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Mensaje { get; set; }
    public DateTime Fecha { get; set; }
}

/// <summary>
/// Paginated response shape expected by the admin panel (ContactosResponse in useContactos.ts).
/// </summary>
public class ContactosPagedResponseDto
{
    public IReadOnlyList<ContactoListItemDto> Data { get; set; } = Array.Empty<ContactoListItemDto>();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

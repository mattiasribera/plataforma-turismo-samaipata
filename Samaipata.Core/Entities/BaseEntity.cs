namespace Samaipata.Core.Entities;

/// <summary>
/// Clase base abstracta para todas las entidades del dominio.
/// Proporciona campos de auditoría y soft delete de forma centralizada.
/// </summary>
public abstract class BaseEntity
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public bool IsDeleted { get; set; } = false;

    public DateTime? DeletedAt { get; set; }

    public string? CreatedBy { get; set; }
}

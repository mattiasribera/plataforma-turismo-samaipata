namespace Samaipata.Core.Entities;

public class RutaTramo : BaseEntity
{
    public Guid Id { get; set; }
    public string ZonaId { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Orden { get; set; }
    public string CoordenadasJson { get; set; } = "[]";
}

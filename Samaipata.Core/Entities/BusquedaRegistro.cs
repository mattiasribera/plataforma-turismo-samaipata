namespace Samaipata.Core.Entities;

/// <summary>
/// One public search that returned results, kept for the admin search analytics (top searched terms).
/// Stores only the normalized term and the hit count: no IP, user agent or session.
/// </summary>
public class BusquedaRegistro : BaseEntity
{
    /// <summary>Maximum stored term length (same bound as the public search query and failed searches).</summary>
    public const int TerminoMaxLength = 200;

    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Trimmed, lowercased search term.</summary>
    public string Termino { get; set; } = string.Empty;

    /// <summary>Number of results the visitor saw for the search, as reported by the web when logging it.</summary>
    public int TotalResultados { get; set; }
}

namespace Samaipata.Infrastructure.Services;

/// <summary>Shared normalization of stored search terms (failed searches and searches with results).</summary>
internal static class SearchTermNormalizer
{
    /// <summary>Trims, lowercases (invariant) and cuts the term to <paramref name="maxLength"/> characters.</summary>
    public static string Normalize(string termino, int maxLength)
    {
        var normalized = termino.Trim().ToLowerInvariant();
        return normalized.Length <= maxLength ? normalized : normalized[..maxLength];
    }
}

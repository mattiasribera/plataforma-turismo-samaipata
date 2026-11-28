namespace Samaipata.Infrastructure.Services;

/// <summary>
/// Builds LIKE/ILIKE patterns from user input. <c>%</c>, <c>_</c> and the escape character itself are escaped so
/// they match literally; pass <see cref="EscapeCharacter"/> to <c>EF.Functions.ILike</c>.
/// </summary>
internal static class LikePattern
{
    /// <summary>Escape character used by <see cref="Contains"/>.</summary>
    public const string EscapeCharacter = "\\";

    /// <summary>A pattern matching any text that contains <paramref name="term"/> literally.</summary>
    public static string Contains(string term)
    {
        var escaped = term
            .Replace(EscapeCharacter, EscapeCharacter + EscapeCharacter)
            .Replace("%", EscapeCharacter + "%")
            .Replace("_", EscapeCharacter + "_");
        return $"%{escaped}%";
    }
}

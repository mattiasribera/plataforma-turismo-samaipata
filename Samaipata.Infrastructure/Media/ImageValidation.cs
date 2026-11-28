using SixLabors.ImageSharp;

namespace Samaipata.Infrastructure.Media;

/// <summary>
/// Outcome of inspecting an uploaded file's bytes.
/// </summary>
public sealed record ImageValidationResult(bool IsValid, string? Format, string? Error)
{
    public static ImageValidationResult Valid(string format) => new(true, format, null);
    public static ImageValidationResult Invalid(string error) => new(false, null, error);
}

/// <summary>
/// Content-based image validation. The file extension is never trusted: the
/// bytes must decode as a raster image whose detected format is allowed.
/// SVG is intentionally unsupported (it can carry script and cause stored XSS).
/// </summary>
public static class ImageValidation
{
    /// <summary>ImageSharp format names accepted by default.</summary>
    public static readonly IReadOnlySet<string> DefaultAllowedFormats =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "JPEG", "PNG", "GIF", "Webp", "BMP" };

    public const string InvalidImageMessage = "El archivo no es una imagen válida o su formato no está permitido.";

    /// <summary>
    /// Identifies the image in <paramref name="content"/> and checks its format.
    /// The stream must be seekable; it is rewound to position 0 afterwards.
    /// </summary>
    public static async Task<ImageValidationResult> ValidateAsync(
        Stream content,
        IReadOnlySet<string> allowedFormats,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(allowedFormats);

        if (!content.CanSeek)
            throw new ArgumentException("The stream must be seekable.", nameof(content));

        var start = content.Position;
        try
        {
            var info = await Image.IdentifyAsync(content, cancellationToken);
            var format = info.Metadata.DecodedImageFormat?.Name;

            if (format is null || !allowedFormats.Contains(format))
                return ImageValidationResult.Invalid(InvalidImageMessage);

            if (info.Width <= 0 || info.Height <= 0)
                return ImageValidationResult.Invalid(InvalidImageMessage);

            return ImageValidationResult.Valid(format);
        }
        // ImageFormatException covers UnknownImageFormatException and
        // InvalidImageContentException (not an image / corrupt image).
        catch (Exception ex) when (ex is ImageFormatException or NotSupportedException)
        {
            return ImageValidationResult.Invalid(InvalidImageMessage);
        }
        finally
        {
            content.Position = start;
        }
    }
}

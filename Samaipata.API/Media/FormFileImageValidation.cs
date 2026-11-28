using Samaipata.Infrastructure.Media;

namespace Samaipata.API.Media;

/// <summary>
/// Adapts an uploaded <see cref="IFormFile"/> to the stream-based <see cref="ImageValidation"/>,
/// so Infrastructure does not depend on ASP.NET's form-file abstraction.
/// </summary>
public static class FormFileImageValidation
{
    /// <summary>
    /// Validates the content of an uploaded form file. A non-seekable upload stream is
    /// buffered into memory first, because the image validation needs to rewind it.
    /// </summary>
    public static async Task<ImageValidationResult> ValidateAsync(
        IFormFile file,
        IReadOnlySet<string> allowedFormats,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        await using var stream = file.OpenReadStream();
        if (stream.CanSeek)
            return await ImageValidation.ValidateAsync(stream, allowedFormats, cancellationToken);

        await using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;
        return await ImageValidation.ValidateAsync(buffer, allowedFormats, cancellationToken);
    }
}

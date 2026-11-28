using Samaipata.Application.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace Samaipata.Infrastructure.Media;

public class ImageOptimizationService : IImageOptimizationService
{
    private const int MAX_WIDTH = 1920;
    private const int QUALITY = 78;
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".webp", ".tiff", ".tif"
    };

    public bool IsSupportedImage(string extension) =>
        SupportedExtensions.Contains(extension);

    public async Task<ImageOptimizationResult> OptimizeImageAsync(Stream input, string originalFileName)
    {
        input.Position = 0;
        var originalSize = input.Length;

        using var image = await Image.LoadAsync(input);

        // Redimensión inteligente si excede MAX_WIDTH
        if (image.Width > MAX_WIDTH)
        {
            var ratio = (double)MAX_WIDTH / image.Width;
            var newHeight = (int)(image.Height * ratio);
            image.Mutate(x => x.Resize(MAX_WIDTH, newHeight));
        }

        // Convertir a WebP con compresión
        var outputStream = new MemoryStream();
        var encoder = new WebpEncoder
        {
            Quality = QUALITY,
            FileFormat = WebpFileFormatType.Lossy,
        };

        await image.SaveAsync(outputStream, encoder);
        outputStream.Position = 0;

        // Nombre del archivo: cambiar extensión a .webp
        var nameWithoutExt = Path.GetFileNameWithoutExtension(originalFileName);
        var webpFileName = $"{nameWithoutExt}.webp";

        return new ImageOptimizationResult(
            Stream: outputStream,
            FileName: webpFileName,
            ContentType: "image/webp",
            OriginalSize: originalSize,
            OptimizedSize: outputStream.Length
        );
    }
}

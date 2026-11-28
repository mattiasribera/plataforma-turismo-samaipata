namespace Samaipata.Application.Interfaces;

/// Resultado de optimización de imagen
public record ImageOptimizationResult(
    Stream Stream,
    string FileName,
    string ContentType,
    long OriginalSize,
    long OptimizedSize
);

/// Servicio de optimización de imágenes con ImageSharp
public interface IImageOptimizationService
{
    Task<ImageOptimizationResult> OptimizeImageAsync(Stream input, string originalFileName);
    bool IsSupportedImage(string extension);
}

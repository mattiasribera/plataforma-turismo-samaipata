namespace Samaipata.Application.Interfaces;

/// Resultado de optimización de video
public record VideoOptimizationResult(
    string FilePath,
    string FileName,
    string ContentType,
    long OriginalSize,
    long OptimizedSize
);

/// Servicio de transcodificación de video con FFmpeg
public interface IVideoOptimizationService
{
    Task<VideoOptimizationResult> OptimizeVideoAsync(Stream input, string originalFileName);
    bool IsSupportedVideo(string extension);
}

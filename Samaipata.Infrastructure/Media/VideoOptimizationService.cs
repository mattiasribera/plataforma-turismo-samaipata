using Samaipata.Application.Interfaces;
using Microsoft.Extensions.Logging;
using FFMpegCore;

namespace Samaipata.Infrastructure.Media;

public class VideoOptimizationService : IVideoOptimizationService
{
    private const int MAX_HEIGHT = 720;
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mov", ".avi", ".mkv", ".webm", ".wmv", ".flv"
    };

    private readonly ILogger<VideoOptimizationService> _logger;

    public VideoOptimizationService(ILogger<VideoOptimizationService> logger)
    {
        _logger = logger;

        // Configurar ruta FFmpeg
        var ffmpegPath = Environment.GetEnvironmentVariable("FFMPEG_PATH")
            ?? (OperatingSystem.IsWindows() ? "C:\\ffmpeg\\bin" : "/usr/bin");
        GlobalFFOptions.Configure(options => options.BinaryFolder = ffmpegPath);
    }

    public bool IsSupportedVideo(string extension) =>
        SupportedExtensions.Contains(extension);

    public async Task<VideoOptimizationResult> OptimizeVideoAsync(Stream input, string originalFileName)
    {
        var originalSize = input.Length;
        var tempInput = Path.GetTempFileName() + Path.GetExtension(originalFileName);
        var tempOutput = Path.GetTempFileName() + ".mp4";

        try
        {
            // Guardar stream a archivo temporal
            await using (var fs = File.Create(tempInput))
            {
                input.Position = 0;
                await input.CopyToAsync(fs);
            }

            _logger.LogInformation("Iniciando transcodificación: {FileName} ({Size} bytes)", originalFileName, originalSize);

            // Transcodificar: H.264 + AAC, max 720p, CRF 28, faststart
            var success = await FFMpegArguments
                .FromFileInput(tempInput)
                .OutputToFile(tempOutput, overwrite: true, options => options
                    .WithVideoCodec("libx264")
                    .WithAudioCodec("aac")
                    .WithAudioBitrate(128)
                    .ForcePixelFormat("yuv420p")
                    .WithVideoFilters(filter => filter.Scale(0, MAX_HEIGHT))
                    .WithConstantRateFactor(28)
                    .WithCustomArgument("-movflags +faststart")
                    .OverwriteExisting()
                )
                .ProcessAsynchronously();

            if (!success || !File.Exists(tempOutput))
            {
                _logger.LogError("FFmpeg falló al transcodificar: {FileName}", originalFileName);
                throw new Exception("La transcodificación de video falló");
            }

            var outputBytes = await File.ReadAllBytesAsync(tempOutput);
            var outputStream = new MemoryStream(outputBytes);
            var nameWithoutExt = Path.GetFileNameWithoutExtension(originalFileName);

            _logger.LogInformation("Video transcodificado: {Orig} ({OrigSize}) -> {Opt} ({OptSize})",
                originalFileName, originalSize, $"{nameWithoutExt}.mp4", outputBytes.Length);

            return new VideoOptimizationResult(
                FilePath: tempOutput,
                FileName: $"{nameWithoutExt}.mp4",
                ContentType: "video/mp4",
                OriginalSize: originalSize,
                OptimizedSize: outputBytes.Length
            );
        }
        finally
        {
            try { if (File.Exists(tempInput)) File.Delete(tempInput); } catch (Exception ex) { _logger.LogWarning(ex, "Failed to clean up temp video: {Path}", tempInput); }
        }
    }
}

using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.Application.Interfaces;
using Samaipata.API.Media;
using Samaipata.Infrastructure.Media;
using Samaipata.Core.Interfaces;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "EditorOrAbove")]
public class UploadController : ControllerBase
{
    private readonly ILogger<UploadController> _logger;
    private readonly IFileService _fileService;
    private readonly IImageOptimizationService _imageOptimizer;
    private readonly IVideoOptimizationService _videoOptimizer;

    private readonly string[] _allowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp" };
    private readonly string[] _allowedVideoExtensions = { ".mp4", ".mov", ".avi", ".mkv", ".webm" };
    private readonly long _maxImageSize = 10 * 1024 * 1024;   // 10 MB
    private readonly long _maxVideoSize = 100 * 1024 * 1024;   // 100 MB

    // Lowercase slug segments separated by single slashes, e.g. "samaipata/atractivos".
    // No dots (so no ".."), no leading/trailing slash, no empty segments.
    private static readonly Regex FolderPattern = new(
        @"^[a-z0-9_-]+(/[a-z0-9_-]+)*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private const int MaxFolderLength = 64;
    private const string InvalidFolderMessage =
        "Carpeta inválida. Use solo minúsculas, números, '-', '_' y '/' (máximo 64 caracteres).";

    /// <summary>
    /// Returns true when <paramref name="folder"/> is a safe storage folder path.
    /// </summary>
    internal static bool IsValidFolder(string? folder) =>
        !string.IsNullOrEmpty(folder)
        && folder.Length <= MaxFolderLength
        && FolderPattern.IsMatch(folder);

    public UploadController(
        ILogger<UploadController> logger,
        IFileService fileService,
        IImageOptimizationService imageOptimizer,
        IVideoOptimizationService videoOptimizer)
    {
        _logger = logger;
        _fileService = fileService;
        _imageOptimizer = imageOptimizer;
        _videoOptimizer = videoOptimizer;
    }

    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("UploadLimit")]
    [HttpPost]
    public async Task<IActionResult> Upload(IFormFile file, [FromQuery] string folder = "samaipata/general")
    {
        if (!IsValidFolder(folder))
            return BadRequest(new { error = InvalidFolderMessage });

        if (file == null || file.Length == 0)
            return BadRequest(new { error = "No se proporcionó archivo." });

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        // Imagen
        if (_imageOptimizer.IsSupportedImage(extension))
            return await ProcessImage(file, folder);

        // Video
        if (_videoOptimizer.IsSupportedVideo(extension))
            return await ProcessVideo(file, folder);

        return BadRequest(new { error = "Formato no soportado. Imágenes: jpg, png, webp, bmp, gif. Videos: mp4, mov, avi." });
    }

    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("UploadLimit")]
    [HttpPost("multiple")]
    public async Task<IActionResult> UploadMultiple(List<IFormFile> files, [FromQuery] string folder = "samaipata/general")
    {
        if (!IsValidFolder(folder))
            return BadRequest(new { error = InvalidFolderMessage });

        if (files == null || files.Count == 0)
            return BadRequest(new { error = "No se han subido archivos." });

        var results = new List<object>();

        foreach (var file in files)
        {
            if (file.Length == 0) continue;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            try
            {
                if (_imageOptimizer.IsSupportedImage(extension))
                {
                    if (file.Length > _maxImageSize) continue;
                    var validation = await FormFileImageValidation.ValidateAsync(file, ImageValidation.DefaultAllowedFormats);
                    if (!validation.IsValid)
                    {
                        _logger.LogWarning("Archivo omitido: contenido no es una imagen válida ({FileName})", file.FileName);
                        continue;
                    }
                    var result = await ProcessImageInternal(file, folder);
                    if (result != null) results.Add(result);
                }
                else if (_videoOptimizer.IsSupportedVideo(extension))
                {
                    if (file.Length > _maxVideoSize) continue;
                    var result = await ProcessVideoInternal(file, folder);
                    if (result != null) results.Add(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error procesando archivo múltiple: {FileName}", file.FileName);
            }
        }

        if (results.Count == 0)
            return BadRequest(new { error = "Ningún archivo fue procesado correctamente." });

        return Ok(new { files = results });
    }

    [HttpDelete("{fileId}")]
    public async Task<IActionResult> Delete(string fileId)
    {
        if (string.IsNullOrWhiteSpace(fileId))
            return BadRequest(new { error = "FileId requerido." });

        var success = await _fileService.DeleteAsync(fileId);
        if (!success)
            return BadRequest(new { error = "No se pudo eliminar el archivo." });

        return Ok(new { message = "Archivo eliminado." });
    }

    // ── Procesamiento de imágenes ──────────────────────────
    private async Task<IActionResult> ProcessImage(IFormFile file, string folder)
    {
        if (file.Length > _maxImageSize)
            return BadRequest(new { error = $"La imagen excede el máximo de {_maxImageSize / 1024 / 1024}MB." });

        var validation = await FormFileImageValidation.ValidateAsync(file, ImageValidation.DefaultAllowedFormats);
        if (!validation.IsValid)
            return BadRequest(new { error = validation.Error });

        var result = await ProcessImageInternal(file, folder);
        if (result == null)
            return BadRequest(new { error = "Error al procesar la imagen." });

        return Ok(result);
    }

    private async Task<object?> ProcessImageInternal(IFormFile file, string folder)
    {
        try
        {
            // 1. Optimizar imagen (resize + convertir a WebP + comprimir)
            await using var input = file.OpenReadStream();
            var optimized = await _imageOptimizer.OptimizeImageAsync(input, file.FileName);

            _logger.LogInformation("Imagen optimizada: {Orig} ({OrigSize}) -> {Opt} ({OptSize}) reducción {Pct}%",
                file.FileName, optimized.OriginalSize, optimized.FileName, optimized.OptimizedSize,
                Math.Round((1 - (double)optimized.OptimizedSize / optimized.OriginalSize) * 100));

            // 2. Subir al storage (Cloudinary o Local)
            var (url, fileId) = await _fileService.UploadAsync(optimized.Stream, optimized.FileName, folder);

            return new
            {
                url,
                fileId,
                fileName = optimized.FileName,
                contentType = optimized.ContentType,
                originalSize = optimized.OriginalSize,
                optimizedSize = optimized.OptimizedSize,
                reductionPercent = Math.Round((1 - (double)optimized.OptimizedSize / optimized.OriginalSize) * 100, 1)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error procesando imagen: {FileName}", file.FileName);
            return null;
        }
    }

    // ── Procesamiento de videos ────────────────────────────
    private async Task<IActionResult> ProcessVideo(IFormFile file, string folder)
    {
        if (file.Length > _maxVideoSize)
            return BadRequest(new { error = $"El video excede el máximo de {_maxVideoSize / 1024 / 1024}MB." });

        var result = await ProcessVideoInternal(file, folder);
        if (result == null)
            return BadRequest(new { error = "Error al procesar el video. Verifica que FFmpeg esté instalado." });

        return Ok(result);
    }

    private async Task<object?> ProcessVideoInternal(IFormFile file, string folder)
    {
        try
        {
            // 1. Transcodificar video (H.264, 720p, compresión)
            await using var input = file.OpenReadStream();
            var optimized = await _videoOptimizer.OptimizeVideoAsync(input, file.FileName);

            // 2. Subir al storage (Cloudinary o Local)
            await using var videoStream = System.IO.File.OpenRead(optimized.FilePath);
            var (url, fileId) = await _fileService.UploadAsync(videoStream, optimized.FileName, folder);

            // Limpiar archivo temporal
            try { if (System.IO.File.Exists(optimized.FilePath)) System.IO.File.Delete(optimized.FilePath); } catch (Exception ex) { _logger.LogWarning(ex, "Failed to clean up temp video: {Path}", optimized.FilePath); }

            _logger.LogInformation("Video optimizado: {Orig} ({OrigSize}) -> {Opt} ({OptSize})",
                file.FileName, optimized.OriginalSize, optimized.FileName, optimized.OptimizedSize);

            return new
            {
                url,
                fileId,
                fileName = optimized.FileName,
                contentType = optimized.ContentType,
                originalSize = optimized.OriginalSize,
                optimizedSize = optimized.OptimizedSize,
                reductionPercent = Math.Round((1 - (double)optimized.OptimizedSize / optimized.OriginalSize) * 100, 1)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error procesando video: {FileName}", file.FileName);
            return null;
        }
    }
}

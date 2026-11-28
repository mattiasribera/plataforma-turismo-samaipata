using Samaipata.Application.Interfaces;
using Samaipata.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.API.Media;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/v1/media")]
[Tags("Media")]
public class MediaController : ControllerBase
{
    private readonly ICloudinaryService _cloudinaryService;
    private readonly ILogger<MediaController> _logger;

    public MediaController(ICloudinaryService cloudinaryService, ILogger<MediaController> logger)
    {
        _cloudinaryService = cloudinaryService;
        _logger = logger;
    }

    // SVG is intentionally excluded: it can embed script (stored XSS).
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    private static readonly IReadOnlySet<string> AllowedImageFormats =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "JPEG", "PNG", "GIF", "Webp" };
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10MB

    /// <summary>
    /// Sube una imagen a Cloudinary.
    /// </summary>
    [HttpPost("upload")]
    [Authorize(Policy = "RoadAdmin")]
    [ProducesResponseType(typeof(UploadResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UploadResponseDto>> Upload(IFormFile file, [FromQuery] string folder = "general")
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = "No se proporcionó archivo" });
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return BadRequest(new { error = $"El archivo excede el tamaño máximo de {MaxFileSizeBytes / 1024 / 1024}MB" });
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return BadRequest(new { error = $"Tipo de archivo no permitido. Usar: {string.Join(", ", AllowedExtensions)}" });
        }

        var validation = await FormFileImageValidation.ValidateAsync(file, AllowedImageFormats);
        if (!validation.IsValid)
        {
            return BadRequest(new { error = validation.Error });
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var (url, publicId) = await _cloudinaryService.UploadImageAsync(stream, file.FileName, folder);

            var response = new UploadResponseDto
            {
                PublicId = publicId,
                Url = url,
                ThumbnailUrl = _cloudinaryService.GetOptimizedUrl(publicId, 200, 200),
                Folder = folder
            };

            _logger.LogInformation("📤 MEDIA UPLOAD: {PublicId} -> {Folder}", publicId, folder);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error subiendo archivo a Cloudinary: {FileName}", file.FileName);
            return BadRequest(new { error = "Error subiendo archivo", details = ex.Message });
        }
    }

    /// <summary>
    /// Sube múltiples imágenes a Cloudinary.
    /// </summary>
    [HttpPost("upload/batch")]
    [Authorize(Policy = "RoadAdmin")]
    [ProducesResponseType(typeof(List<UploadResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UploadResponseDto>>> UploadBatch([FromForm] List<IFormFile> files, [FromQuery] string folder = "general")
    {
        if (files == null || files.Count == 0)
        {
            return BadRequest(new { error = "No se proporcionaron archivos" });
        }

        var results = new List<UploadResponseDto>();

        foreach (var file in files)
        {
            if (file.Length > MaxFileSizeBytes)
            {
                _logger.LogWarning("Archivo omitido por tamaño: {FileName} ({Size}MB)", file.FileName, file.Length / 1024 / 1024);
                continue;
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (file.Length == 0 || !AllowedExtensions.Contains(extension))
            {
                _logger.LogWarning("Archivo omitido por tipo no permitido: {FileName}", file.FileName);
                continue;
            }

            var validation = await FormFileImageValidation.ValidateAsync(file, AllowedImageFormats);
            if (!validation.IsValid)
            {
                _logger.LogWarning("Archivo omitido: contenido no es una imagen válida ({FileName})", file.FileName);
                continue;
            }

            try
            {
                await using var stream = file.OpenReadStream();
                var (url, publicId) = await _cloudinaryService.UploadImageAsync(stream, file.FileName, folder);

                results.Add(new UploadResponseDto
                {
                    PublicId = publicId,
                    Url = url,
                    ThumbnailUrl = _cloudinaryService.GetOptimizedUrl(publicId, 200, 200),
                    Folder = folder
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error subiendo archivo: {FileName}", file.FileName);
            }
        }

        return Ok(results);
    }

    /// <summary>
    /// Obtiene la URL optimizada de una imagen.
    /// </summary>
    [HttpGet("url/{**publicId}")]
    [AllowAnonymous]
    public ActionResult<string> GetOptimizedUrl(string publicId, [FromQuery] int? width = null, [FromQuery] int? height = null)
    {
        var url = _cloudinaryService.GetOptimizedUrl(publicId, width, height);
        return Ok(new { url });
    }

    /// <summary>
    /// Elimina una imagen de Cloudinary.
    /// </summary>
    [HttpDelete("{publicId}")]
    [Authorize(Policy = "RoadAdmin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(string publicId)
    {
        var success = await _cloudinaryService.DeleteImageAsync(publicId);

        if (success)
        {
            _logger.LogInformation("🗑️ MEDIA DELETE: {PublicId}", publicId);
            return Ok(new { message = "Imagen eliminada", publicId });
        }

        return BadRequest(new { error = "No se pudo eliminar la imagen" });
    }

    /// <summary>
    /// Genera firma para Cloudinary Media Library Widget.
    /// </summary>
    [HttpGet("signature")]
    [Authorize(Policy = "EditorOrAbove")]
    public ActionResult<MediaSignatureResponse> GetSignature()
    {
        try
        {
            var signature = _cloudinaryService.GenerateSignature();
            return Ok(signature);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating Cloudinary signature");
            return StatusCode(500, new { error = "Error configurando la firma de Cloudinary" });
        }
    }

    /// <summary>
    /// Busca imágenes en Cloudinary.
    /// </summary>
    [HttpGet("search")]
    [Authorize(Policy = "EditorOrAbove")]
    public async Task<ActionResult<SearchResponse>> Search([FromQuery] string? folder, [FromQuery] int maxResults = 20, [FromQuery] string? nextCursor = null)
    {
        var result = await _cloudinaryService.SearchImagesAsync(folder, maxResults, nextCursor);
        return Ok(result);
    }

  [HttpGet("folders")]
  [Authorize(Policy = "EditorOrAbove")]
  public async Task<ActionResult<List<string>>> GetFolders() {
    var folders = await _cloudinaryService.ListFoldersAsync();
    return Ok(folders);
  }

  [HttpPost("folders")]
  [Authorize(Policy = "EditorOrAbove")]
  public async Task<IActionResult> CreateFolder([FromBody] Dictionary<string, string> body) {
    if (!body.TryGetValue("path", out var path) || string.IsNullOrWhiteSpace(path))
      return BadRequest(new { error = "path is required" });
    var ok = await _cloudinaryService.CreateFolderAsync(path);
    return ok ? Ok(new { message = "Folder created" }) : BadRequest(new { error = "Failed to create folder" });
  }

  [HttpPut("rename")]
  [Authorize(Policy = "EditorOrAbove")]
  public async Task<IActionResult> RenameAsset([FromBody] Dictionary<string, string> body) {
    if (!body.TryGetValue("fromPublicId", out var from) || !body.TryGetValue("toPublicId", out var to))
      return BadRequest(new { error = "fromPublicId and toPublicId required" });
    var ok = await _cloudinaryService.MoveAssetAsync(from, to);
    return ok ? Ok(new { message = "Asset renamed" }) : BadRequest(new { error = "Failed to rename" });
  }

  [HttpGet("tags/{**publicId}")]
  [Authorize(Policy = "EditorOrAbove")]
  public async Task<ActionResult<List<string>>> GetAssetTags(string publicId) {
    var tags = await _cloudinaryService.GetAssetTagsAsync(publicId);
    return Ok(tags);
  }

  [HttpPost("tags")]
  [Authorize(Policy = "EditorOrAbove")]
  public async Task<IActionResult> AddTags([FromBody] TagRequest request) {
    if (string.IsNullOrEmpty(request.PublicId) || request.Tags == null || !request.Tags.Any())
      return BadRequest(new { error = "publicId and tags required" });
    var ok = await _cloudinaryService.AddTagsAsync(request.PublicId, request.Tags);
    return ok ? Ok(new { message = "Tags added" }) : BadRequest(new { error = "Failed to add tags" });
  }

  [HttpDelete("tags")]
  [Authorize(Policy = "EditorOrAbove")]
  public async Task<IActionResult> RemoveTags([FromBody] TagRequest request) {
    if (string.IsNullOrEmpty(request.PublicId) || request.Tags == null || !request.Tags.Any())
      return BadRequest(new { error = "publicId and tags required" });
    var ok = await _cloudinaryService.RemoveTagsAsync(request.PublicId, request.Tags);
    return ok ? Ok(new { message = "Tags removed" }) : BadRequest(new { error = "Failed to remove tags" });
  }

  [HttpGet("tags")]
  [Authorize(Policy = "EditorOrAbove")]
  public async Task<ActionResult<List<string>>> GetAllTags() {
    var tags = await _cloudinaryService.GetAllTagsAsync();
    return Ok(tags);
  }
}

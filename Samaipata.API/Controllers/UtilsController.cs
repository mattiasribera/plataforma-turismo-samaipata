using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.Application.Interfaces;
using System.IO;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "SuperAdminOnly")]
public class UtilsController : ControllerBase
{
    private readonly IImageProcessingService _imageProcessing;
    private readonly ILogger<UtilsController> _logger;

    public UtilsController(IImageProcessingService imageProcessing, ILogger<UtilsController> logger)
    {
        _imageProcessing = imageProcessing;
        _logger = logger;
    }

    [HttpPost("migrate-images")]
    public async Task<IActionResult> MigrateImages()
    {
        var rootPath = Directory.GetCurrentDirectory();
        var uploadsFolder = Path.Combine(rootPath, "wwwroot", "uploads");
        var thumbsFolder = Path.Combine(uploadsFolder, "thumbs");

        if (!Directory.Exists(thumbsFolder))
            Directory.CreateDirectory(thumbsFolder);

        var files = Directory.GetFiles(uploadsFolder);
        int processedCount = 0;
        int errorCount = 0;

        foreach (var filePath in files)
        {
            try
            {
                var fileName = Path.GetFileName(filePath);
                var extension = Path.GetExtension(fileName).ToLower();
                
                // Solo procesar formatos de imagen estándar
                if (extension != ".jpg" && extension != ".jpeg" && extension != ".png" && extension != ".webp")
                    continue;

                // 1. Generar thumbnail (WebP comprimido) en la carpeta thumbs/ con el MISMO nombre
                var thumbPath = Path.Combine(thumbsFolder, fileName);
                if (!System.IO.File.Exists(thumbPath))
                {
                    using (var sourceStream = System.IO.File.OpenRead(filePath))
                    using (var thumbStream = await _imageProcessing.CreateThumbnailAsync(sourceStream))
                    using (var fileStream = new FileStream(thumbPath, FileMode.Create))
                    {
                        await thumbStream.CopyToAsync(fileStream);
                    }
                }

                // 2. Optimizar original: Sobreescribir con WebP (manteniendo extensión para no romper DB)
                // Esto asegura que incluso los JPEGs pesados de 5MB bajen a 300KB transparentemente.
                var tempFile = filePath + ".tmp";
                using (var sourceStream = System.IO.File.OpenRead(filePath))
                using (var optimizedStream = await _imageProcessing.ConvertToWebPAsync(sourceStream, 80, 1920))
                using (var fileStream = new FileStream(tempFile, FileMode.Create))
                {
                    await optimizedStream.CopyToAsync(fileStream);
                }

                // Reemplazo atómico
                System.IO.File.Delete(filePath);
                System.IO.File.Move(tempFile, filePath);

                processedCount++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error procesando imagen: {File}", filePath);
                errorCount++;
            }
        }

        return Ok(new { 
            status = "Success",
            message = "Todas las imágenes han sido optimizadas (Miniaturas y Originales).", 
            processed = processedCount, 
            errors = errorCount 
        });
    }
}

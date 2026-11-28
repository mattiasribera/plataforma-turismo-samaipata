using System.IO;
using System.Threading.Tasks;

namespace Samaipata.Application.Interfaces;

public interface IImageProcessingService
{
    /// <summary>
    /// Convierte una imagen a formato WebP con la calidad especificada y un ancho máximo opcional.
    /// </summary>
    /// <param name="imageStream">Stream de la imagen original.</param>
    /// <param name="quality">Calidad del WebP (1-100). Por defecto 80.</param>
    /// <param name="maxWidth">Ancho máximo para redimensionar (opcional).</param>
    /// <returns>Stream de la imagen convertida.</returns>
    Task<Stream> ConvertToWebPAsync(Stream imageStream, int quality = 80, int? maxWidth = null);

    /// <summary>
    /// Crea una miniatura de 400x300px en formato WebP usando modo Crop.
    /// </summary>
    /// <param name="imageStream">Stream de la imagen original.</param>
    /// <returns>Stream de la miniatura.</returns>
    Task<Stream> CreateThumbnailAsync(Stream imageStream);
}

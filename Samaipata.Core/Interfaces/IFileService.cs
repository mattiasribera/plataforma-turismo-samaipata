namespace Samaipata.Core.Interfaces;

/// <summary>
/// Interfaz abstracta para servicios de almacenamiento de archivos multimedia.
/// Permite cambiar entre proveedores (Cloudinary, Local, S3, etc.) sin cambiar código.
/// </summary>
public interface IFileService
{
    /// <summary>
    /// Sube un archivo al storage
    /// </summary>
    /// <param name="fileStream">Stream del archivo</param>
    /// <param name="fileName">Nombre original del archivo</param>
    /// <param name="folder">Carpeta o ruta donde guardar (ej: "atractivos", "servicios")</param>
    /// <returns>Tupla con (Url pública, Identificador único para eliminar)</returns>
    Task<(string Url, string FileId)> UploadAsync(Stream fileStream, string fileName, string folder);

    /// <summary>
    /// Sube múltiples archivos al storage
    /// </summary>
    Task<List<(string Url, string FileId)>> UploadManyAsync(IEnumerable<(Stream Stream, string FileName)> files, string folder);

    /// <summary>
    /// Elimina un archivo del storage
    /// </summary>
    /// <param name="fileId">Identificador único del archivo (PublicId para Cloudinary, path para Local)</param>
    Task<bool> DeleteAsync(string fileId);

    /// <summary>
    /// Obtiene la URL pública de un archivo
    /// </summary>
    string GetUrl(string fileId);

    /// <summary>
    /// Obtiene la URL con transformaciones (resizing, formato, etc.)
    /// </summary>
    string GetOptimizedUrl(string fileId, int? width = null, int? height = null, string quality = "auto", string format = "auto");
}

/// <summary>
/// Resultado de una operación de upload
/// </summary>
public record FileUploadResult(string Url, string FileId, bool Success, string? Error = null);
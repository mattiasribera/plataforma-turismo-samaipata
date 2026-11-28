using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Media;

/// <summary>
/// Implementación de IFileService usando Cloudinary.
/// </summary>
public class CloudinaryFileService : IFileService
{
    private readonly Cloudinary? _cloudinary;
    private readonly ILogger<CloudinaryFileService> _logger;

    public CloudinaryFileService(IConfiguration configuration, ILogger<CloudinaryFileService> logger)
    {
        _logger = logger;

        var cloudName = configuration["Cloudinary:CloudName"];
        var apiKey = configuration["Cloudinary:ApiKey"];
        var apiSecret = configuration["Cloudinary:ApiSecret"];

        if (string.IsNullOrEmpty(cloudName) || string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(apiSecret))
        {
            _logger.LogWarning("Cloudinary configuration missing - service will throw if used");
        }
        else
        {
            var account = new Account(cloudName, apiKey, apiSecret);
            _cloudinary = new Cloudinary(account);
            _logger.LogInformation("CloudinaryFileService initialized with cloud: {CloudName}", cloudName);
        }
    }

    public async Task<(string Url, string FileId)> UploadAsync(Stream fileStream, string fileName, string folder)
    {
        if (_cloudinary == null)
            throw new InvalidOperationException("Cloudinary not configured");

        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(fileName, fileStream),
            Folder = folder,
            UseFilename = true,
            UniqueFilename = true,
            Overwrite = false,
            EagerTransforms = new List<Transformation>
            {
                new Transformation().Quality("auto").FetchFormat("webp"),
                new Transformation().Width(400).Height(300).Crop("fill").Quality("auto").FetchFormat("webp")
            }
        };

        var result = await _cloudinary.UploadAsync(uploadParams);

        if (result.StatusCode != System.Net.HttpStatusCode.OK)
        {
            _logger.LogError("Cloudinary upload failed: {Error}", result.Error?.Message);
            throw new InvalidOperationException($"Upload failed: {result.Error?.Message}");
        }

        _logger.LogInformation("Uploaded to Cloudinary: {PublicId}", result.PublicId);
        return (result.SecureUrl.ToString(), result.PublicId ?? "");
    }

    public async Task<List<(string Url, string FileId)>> UploadManyAsync(
        IEnumerable<(Stream Stream, string FileName)> files, string folder)
    {
        var results = new List<(string Url, string FileId)>();
        foreach (var file in files)
        {
            try
            {
                var result = await UploadAsync(file.Stream, file.FileName, folder);
                results.Add(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to upload: {FileName}", file.FileName);
            }
        }
        return results;
    }

    public async Task<bool> DeleteAsync(string fileId)
    {
        if (_cloudinary == null || string.IsNullOrEmpty(fileId))
            return false;

        try
        {
            var result = await _cloudinary.DestroyAsync(new DeletionParams(fileId));
            return result.Result == "ok";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete from Cloudinary: {FileId}", fileId);
            return false;
        }
    }

    public string GetUrl(string fileId)
    {
        if (string.IsNullOrEmpty(fileId))
            return "";
        
        return _cloudinary?.Api.UrlImgUp.BuildUrl(fileId) ?? fileId;
    }

    public string GetOptimizedUrl(string fileId, int? width = null, int? height = null, 
        string quality = "auto", string format = "auto")
    {
        if (string.IsNullOrEmpty(fileId) || _cloudinary == null)
            return fileId;

        var transformation = new Transformation();
        if (width.HasValue) transformation = transformation.Width(width.Value);
        if (height.HasValue) transformation = transformation.Height(height.Value);
        if (!string.IsNullOrEmpty(quality)) transformation = transformation.Quality(quality);
        if (!string.IsNullOrEmpty(format)) transformation = transformation.FetchFormat(format);
        transformation = transformation.Flags("lossy");

        return _cloudinary.Api.UrlImgUp.Transform(transformation).BuildUrl(fileId);
    }
}
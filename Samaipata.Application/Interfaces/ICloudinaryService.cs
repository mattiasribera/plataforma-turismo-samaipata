using Samaipata.Application.DTOs;

namespace Samaipata.Application.Interfaces;

public interface ICloudinaryService
{
    Task<(string Url, string PublicId)> UploadImageAsync(Stream imageStream, string fileName, string folder);
    Task<List<(string Url, string PublicId)>> UploadImagesAsync(IEnumerable<(Stream Stream, string FileName)> images, string folder);
    Task<bool> DeleteImageAsync(string publicId);
    string GetOptimizedUrl(string publicId, int? width = null, int? height = null, string quality = "auto", string format = "webp");
    string GetSecureUrl(string publicId);
    MediaSignatureResponse GenerateSignature();
  Task<SearchResponse> SearchImagesAsync(string? folder = null, int maxResults = 20, string? nextCursor = null);
  Task<List<string>> ListFoldersAsync();
  Task<bool> CreateFolderAsync(string path);
  Task<bool> MoveAssetAsync(string fromPublicId, string toPublicId);
  Task<List<string>> GetAssetTagsAsync(string publicId);
  Task<bool> AddTagsAsync(string publicId, IEnumerable<string> tags);
  Task<bool> RemoveTagsAsync(string publicId, IEnumerable<string> tags);
  Task<List<string>> GetAllTagsAsync();
}

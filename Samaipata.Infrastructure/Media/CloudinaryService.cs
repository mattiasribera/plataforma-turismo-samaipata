using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Samaipata.Application.Interfaces;
using Samaipata.Application.DTOs;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using System.Text;
using System.Net.Http;

namespace Samaipata.Infrastructure.Media;

public class CloudinaryService : ICloudinaryService
{
    private readonly Cloudinary _cloudinary;
    private readonly ILogger<CloudinaryService> _logger;

    private readonly bool _isEnabled;

    public CloudinaryService(IConfiguration configuration, ILogger<CloudinaryService> logger)
    {
        _logger = logger;

        var cloudName = configuration["Cloudinary:CloudName"];
        var apiKey = configuration["Cloudinary:ApiKey"];
        var apiSecret = configuration["Cloudinary:ApiSecret"];

        if (string.IsNullOrEmpty(cloudName) || string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(apiSecret))
        {
            _isEnabled = false;
            _logger.LogWarning("Cloudinary configuration is missing — image upload services will be disabled");
            _cloudinary = null!;
            return;
        }

        _isEnabled = true;
        var account = new Account(cloudName, apiKey, apiSecret);
        _cloudinary = new Cloudinary(account);
        _logger.LogInformation("Cloudinary service initialized with cloud name: {CloudName}", cloudName);
    }

    public async Task<(string Url, string PublicId)> UploadImageAsync(Stream imageStream, string fileName, string folder)
    {
        if (!_isEnabled) return ("", "");

        try
        {
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(fileName, imageStream),
                Folder = folder,
                UseFilename = true,
                UniqueFilename = true,
                Overwrite = false,
                AutoTagging = 0.5f, // Cloudinary AI auto-tagging (0.0-1.0 confidence threshold)
                EagerTransforms = new List<Transformation>
                {
                    new Transformation().Quality("auto").FetchFormat("webp"),
                    new Transformation().Width(400).Height(300).Crop("fill").Quality("auto").FetchFormat("webp")
                }
            };

            var uploadResult = await _cloudinary.UploadAsync(uploadParams);

            if (uploadResult.StatusCode != System.Net.HttpStatusCode.OK)
            {
                _logger.LogError("Cloudinary upload failed: {Error}", uploadResult.Error?.Message);
                throw new InvalidOperationException($"Failed to upload image: {uploadResult.Error?.Message}");
            }

            _logger.LogInformation("Image uploaded successfully. PublicId: {PublicId}, Url: {Url}",
                uploadResult.PublicId, uploadResult.SecureUrl);

            return (uploadResult.SecureUrl.ToString(), uploadResult.PublicId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading image to Cloudinary");
            throw;
        }
    }

    public async Task<List<(string Url, string PublicId)>> UploadImagesAsync(
        IEnumerable<(Stream Stream, string FileName)> images, string folder)
    {
        if (!_isEnabled) return new List<(string Url, string PublicId)>();

        var results = new List<(string Url, string PublicId)>();

        foreach (var image in images)
        {
            try
            {
                var result = await UploadImageAsync(image.Stream, image.FileName, folder);
                results.Add(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to upload image: {FileName}", image.FileName);
                // Continuamos con las demás imágenes
            }
        }

        return results;
    }

    public async Task<bool> DeleteImageAsync(string publicId)
    {
        if (!_isEnabled) return false;

        try
        {
            var deleteParams = new DeletionParams(publicId);
            var result = await _cloudinary.DestroyAsync(deleteParams);

            if (result.Result == "ok")
            {
                _logger.LogInformation("Image deleted successfully: {PublicId}", publicId);
                return true;
            }

            _logger.LogWarning("Failed to delete image: {PublicId}, Result: {Result}", publicId, result.Result);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting image from Cloudinary: {PublicId}", publicId);
            return false;
        }
    }

    public string GetOptimizedUrl(string publicId, int? width = null, int? height = null,
        string quality = "auto", string format = "webp")
    {
        if (!_isEnabled) return publicId;

        var transformation = new Transformation();

        if (width.HasValue)
            transformation = transformation.Width(width.Value);

        if (height.HasValue)
            transformation = transformation.Height(height.Value);

        if (!string.IsNullOrEmpty(quality))
            transformation = transformation.Quality(quality);

        if (!string.IsNullOrEmpty(format))
            transformation = transformation.FetchFormat(format);

        // Agregar compresión automática
        transformation = transformation.Flags("lossy");

        var url = _cloudinary.Api.UrlImgUp
            .Transform(transformation)
            .BuildUrl(publicId);

        return url;
    }

    public string GetSecureUrl(string publicId)
    {
        if (!_isEnabled) return publicId;
        return _cloudinary.Api.UrlImgUp.Secure(true).BuildUrl(publicId);
    }

    public MediaSignatureResponse GenerateSignature()
    {
        if (!_isEnabled) return new MediaSignatureResponse();
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        
        var signParams = new Dictionary<string, object>
        {
            { "timestamp", timestamp },
            { "cloud_name", _cloudinary.Api.Account.Cloud }
        };

        var signature = _cloudinary.Api.SignParameters(signParams);
        
        return new MediaSignatureResponse
        {
            Signature = signature,
            Timestamp = timestamp,
            ApiKey = _cloudinary.Api.Account.ApiKey,
            CloudName = _cloudinary.Api.Account.Cloud
        };
    }

    public async Task<SearchResponse> SearchImagesAsync(string? folder = null, int maxResults = 20, string? nextCursor = null)
    {
        if (!_isEnabled) return new SearchResponse();

        var dynamicFolders = string.IsNullOrWhiteSpace(folder) || await UsesDynamicFoldersAsync();
        var expression = BuildSearchExpression(folder, dynamicFolders);

        var search = new CloudinaryDotNet.Search(_cloudinary.Api)
            .Expression(expression)
            .MaxResults(maxResults)
            .SortBy("created_at", "desc")
            .WithField("tags")
            .WithField("image_metadata");

        if (!string.IsNullOrEmpty(nextCursor))
            search.NextCursor(nextCursor);

        var result = await search.ExecuteAsync();

        return new SearchResponse
        {
            TotalCount = (int)result.TotalCount,
            NextCursor = result.NextCursor,
            Assets = result.Resources?.Select(r => new SearchAsset
            {
                PublicId = r.PublicId,
                Url = r.SecureUrl?.ToString() ?? r.Url?.ToString() ?? "",
                Format = r.Format,
                Width = r.Width,
                Height = r.Height,
                Bytes = r.Bytes,
                CreatedAt = DateTime.TryParse(r.CreatedAt, out var dt) ? dt : null,
                Tags = r.Tags?.ToList() ?? new()
            }).ToList() ?? new()
        };
    }

    // Folder mode is an account-wide setting, so it is resolved once per process.
    private static bool? _dynamicFoldersCache;

    /// <summary>
    /// Builds a Search API expression. "folder=" / "asset_folder=" are exact matches and never
    /// match a "/*" suffix; the prefix form is "field:path/*". Fixed-folder accounts search
    /// "folder", dynamic-folder accounts search "asset_folder".
    /// See https://cloudinary.com/documentation/search_method and search_expressions.
    /// </summary>
    internal static string BuildSearchExpression(string? folder, bool dynamicFolders)
    {
        if (string.IsNullOrWhiteSpace(folder)) return "resource_type:image";

        var field = dynamicFolders ? "asset_folder" : "folder";
        var path = EscapeSearchValue(folder.Trim().TrimEnd('/'));
        return $"resource_type:image AND {field}:{path}/*";
    }

    // Unquoted search values must escape these characters and whitespace with a backslash.
    private static string EscapeSearchValue(string value)
    {
        const string reserved = "!(){}[]*^~?:\\=&><\"";
        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (reserved.Contains(c) || char.IsWhiteSpace(c)) sb.Append('\\');
            sb.Append(c);
        }
        return sb.ToString();
    }

    /// <summary>Reads settings.folder_mode from a GET /config?settings=true response.</summary>
    internal static bool? ParseDynamicFolderMode(string json)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("settings", out var settings)
                && settings.TryGetProperty("folder_mode", out var mode))
            {
                return mode.GetString() switch
                {
                    "dynamic" => true,
                    "fixed" => false,
                    _ => null
                };
            }
        }
        catch (System.Text.Json.JsonException) { }
        return null;
    }

    private async Task<bool> UsesDynamicFoldersAsync()
    {
        if (_dynamicFoldersCache is { } cached) return cached;

        try
        {
            using var client = MakeCloudinaryClient();
            var json = await client.GetStringAsync(
                $"https://api.cloudinary.com/v1_1/{_cloudinary.Api.Account.Cloud}/config?settings=true");
            var mode = ParseDynamicFolderMode(json);
            if (mode is { } resolved)
            {
                _dynamicFoldersCache = resolved;
                return resolved;
            }
            _logger.LogWarning("Cloudinary config response has no folder_mode; assuming dynamic folders");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read Cloudinary folder mode; assuming dynamic folders");
        }

        // Not cached so the next search retries the lookup.
        return true;
    }

  private HttpClient MakeCloudinaryClient() {
    var client = new HttpClient();
    var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_cloudinary.Api.Account.ApiKey}:{_cloudinary.Api.Account.ApiSecret}"));
    client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", auth);
    client.Timeout = TimeSpan.FromSeconds(15);
    return client;
  }

  public async Task<List<string>> ListFoldersAsync() {
    if (!_isEnabled) return new List<string>();
    try {
      var client = MakeCloudinaryClient();
      var cloud = _cloudinary.Api.Account.Cloud;
      var result = new List<string>();
      var top = await client.GetStringAsync($"https://api.cloudinary.com/v1_1/{cloud}/folders?max_results=100");
      var topDoc = System.Text.Json.JsonDocument.Parse(top);
      foreach (var f in topDoc.RootElement.GetProperty("folders").EnumerateArray()) {
        var name = f.GetProperty("name").GetString() ?? "";
        result.Add(name);
        try {
          var sub = await client.GetStringAsync($"https://api.cloudinary.com/v1_1/{cloud}/folders/{name}?max_results=100");
          var subDoc = System.Text.Json.JsonDocument.Parse(sub);
          foreach (var sf in subDoc.RootElement.GetProperty("folders").EnumerateArray()) {
            result.Add(sf.GetProperty("path").GetString() ?? "");
          }
        } catch { }
      }
      return result;
    } catch { return new List<string>(); }
  }

  public async Task<bool> CreateFolderAsync(string path) {
    if (!_isEnabled) return false;
    try {
      var content = new FormUrlEncodedContent(new Dictionary<string, string>{{ "path", path }});
      var response = await MakeCloudinaryClient().PostAsync($"https://api.cloudinary.com/v1_1/{_cloudinary.Api.Account.Cloud}/folders/{path}", content);
      return response.IsSuccessStatusCode;
    } catch { return false; }
  }

  public async Task<List<string>> GetAssetTagsAsync(string publicId) {
    if (!_isEnabled) return new();
    try {
      var client = MakeCloudinaryClient();
      var cloud = _cloudinary.Api.Account.Cloud;
      var json = await client.GetStringAsync($"https://api.cloudinary.com/v1_1/{cloud}/resources/image/upload/{publicId}?fields=tags");
      var doc = System.Text.Json.JsonDocument.Parse(json);
      return doc.RootElement.GetProperty("tags").EnumerateArray().Select(t => t.GetString() ?? "").ToList();
    } catch { return new(); }
  }

  public async Task<bool> AddTagsAsync(string publicId, IEnumerable<string> tags) {
    if (!_isEnabled) return false;
    try {
      var client = MakeCloudinaryClient();
      var cloud = _cloudinary.Api.Account.Cloud;
      var content = new FormUrlEncodedContent(new Dictionary<string, string> {
        { "public_ids[]", publicId }, { "tags", string.Join(",", tags) }
      });
      var resp = await client.PostAsync($"https://api.cloudinary.com/v1_1/{cloud}/tags", content);
      return resp.IsSuccessStatusCode;
    } catch { return false; }
  }

  public async Task<bool> RemoveTagsAsync(string publicId, IEnumerable<string> tags) {
    if (!_isEnabled) return false;
    try {
      var client = MakeCloudinaryClient();
      var cloud = _cloudinary.Api.Account.Cloud;
      var content = new FormUrlEncodedContent(new Dictionary<string, string> {
        { "public_ids[]", publicId }, { "tags", string.Join(",", tags) }, { "command", "remove" }
      });
      var resp = await client.PostAsync($"https://api.cloudinary.com/v1_1/{cloud}/tags", content);
      return resp.IsSuccessStatusCode;
    } catch { return false; }
  }

  public async Task<List<string>> GetAllTagsAsync() {
    if (!_isEnabled) return new();
    try {
      var client = MakeCloudinaryClient();
      var cloud = _cloudinary.Api.Account.Cloud;
      var json = await client.GetStringAsync($"https://api.cloudinary.com/v1_1/{cloud}/tags/image");
      var doc = System.Text.Json.JsonDocument.Parse(json);
      return doc.RootElement.GetProperty("tags").EnumerateArray()
        .Select(t => t.GetProperty("tag").GetString() ?? "").ToList();
    } catch { return new(); }
  }

  public async Task<bool> MoveAssetAsync(string fromPublicId, string toPublicId) {
    if (!_isEnabled) return false;
    try {
      var content = new FormUrlEncodedContent(new Dictionary<string, string>{
        { "from_public_id", fromPublicId }, { "to_public_id", toPublicId }, { "overwrite", "true" }
      });
      var response = await MakeCloudinaryClient().PostAsync($"https://api.cloudinary.com/v1_1/{_cloudinary.Api.Account.Cloud}/rename", content);
      return response.IsSuccessStatusCode;
    } catch { return false; }
  }
}

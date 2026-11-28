using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Services;

public class AbcCarreteraClient : IAbcCarreteraClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly ILogger<AbcCarreteraClient> _logger;

    public AbcCarreteraClient(
        IHttpClientFactory httpClientFactory,
        IMemoryCache cache,
        ILogger<AbcCarreteraClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _logger = logger;
    }

    public async Task<object?> GetEstadoAsync()
    {
        const string cacheKey = "abc-estado-cache";
        const int cacheMinutes = 15;

        if (_cache.TryGetValue(cacheKey, out object? cached))
            return cached;

        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(30);
            var response = await client.GetStringAsync("https://transitabilidad.abc.gob.bo/api/v1/data");
            var data = System.Text.Json.JsonSerializer.Deserialize<object>(response);
            _cache.Set(cacheKey, data, TimeSpan.FromMinutes(cacheMinutes));
            return data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching ABC estado");
            return null;
        }
    }

    public async Task<object?> GetGeoJsonRuta7Async()
    {
        const string cacheKey = "abc-geojson-ruta7";
        const int cacheMinutes = 60;

        if (_cache.TryGetValue(cacheKey, out object? cached))
            return cached;

        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(60);
            var response = await client.GetStringAsync("https://transitabilidad.abc.gob.bo/shapes/rvf-2026.geojson");

            var geoJson = System.Text.Json.JsonDocument.Parse(response);
            var root = geoJson.RootElement;

            var filteredFeatures = new List<object>();
            if (root.TryGetProperty("features", out var features))
            {
                foreach (var feature in features.EnumerateArray())
                {
                    if (feature.TryGetProperty("properties", out var props) &&
                        props.TryGetProperty("RUTA", out var ruta) &&
                        ruta.GetInt32() == 7)
                    {
                        filteredFeatures.Add(feature);
                    }
                }
            }

            var result = new
            {
                type = "FeatureCollection",
                features = filteredFeatures,
                metadata = new
                {
                    fuente = "ABC Bolivia",
                    ruta = "7",
                    cache = $"{cacheMinutes}min"
                }
            };

            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(cacheMinutes));
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching ABC GeoJSON");
            return null;
        }
    }
}

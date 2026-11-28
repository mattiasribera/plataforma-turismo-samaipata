using System.Diagnostics.Metrics;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;

namespace Samaipata.Infrastructure.External;

public class ClimaService : IClimaService
{
    private static readonly Meter s_meter = new("Samaipata", "1.0.0");
    private static readonly Counter<long> s_cacheHits = s_meter.CreateCounter<long>(
        "samaipata_cache_hits_total", description: "Cache hit/miss count", unit: "{request}");

    private readonly HttpClient _httpClient;
    private readonly IDistributedCache _cache;
    private readonly ILogger<ClimaService> _logger;
    private readonly IConfiguration _configuration;

    private const string CacheKey = "clima_samaipata";
    private const string CacheKeyExtendido = "clima_extendido";
    private const double Lat = -18.17;
    private const double Lon = -63.87;

    public ClimaService(
        HttpClient httpClient,
        IDistributedCache cache,
        ILogger<ClimaService> logger,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _cache = cache;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<ClimaActualDto> GetClimaSamaipataAsync()
    {
        var cached = await _cache.GetStringAsync(CacheKey);
        if (!string.IsNullOrEmpty(cached))
        {
            s_cacheHits.Add(1, new("cache", "clima"), new("result", "hit"));
            return JsonSerializer.Deserialize<ClimaActualDto>(cached)!;
        }

        s_cacheHits.Add(1, new("cache", "clima"), new("result", "miss"));

        var apiKey = _configuration["OpenWeatherMap:ApiKey"]
            ?? Environment.GetEnvironmentVariable("OPENWEATHER_API_KEY")
            ?? string.Empty;

        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("OpenWeatherMap API key no configurada, devolviendo datos mock");
            var mock = GetMockClima();
            await _cache.SetStringAsync(CacheKey, JsonSerializer.Serialize(mock),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30) });
            return mock;
        }

        try
        {
            var url = $"https://api.openweathermap.org/data/2.5/weather?lat={Lat}&lon={Lon}&units=metric&lang=es&appid={apiKey}";
            var response = await _httpClient.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("OpenWeatherMap respondió {StatusCode}", response.StatusCode);
                var fallback = GetMockClima();
                await _cache.SetStringAsync(CacheKey, JsonSerializer.Serialize(fallback),
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) });
                return fallback;
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var dto = new ClimaActualDto
            {
                Temperatura = root.GetProperty("main").GetProperty("temp").GetDouble(),
                SensacionTermica = root.GetProperty("main").GetProperty("feels_like").GetDouble(),
                Humedad = root.GetProperty("main").GetProperty("humidity").GetInt32(),
                Viento = root.GetProperty("wind").GetProperty("speed").GetDouble(),
                Condicion = root.GetProperty("weather")[0].GetProperty("main").GetString() ?? "Desconocido",
                Descripcion = root.GetProperty("weather")[0].GetProperty("description").GetString() ?? "",
                Icono = root.GetProperty("weather")[0].GetProperty("icon").GetString() ?? "01d",
                ProbabilidadLluvia = root.TryGetProperty("rain", out var rain)
                    ? rain.GetProperty("1h").GetDouble()
                    : 0,
                UltimaActualizacion = DateTime.UtcNow,
                Ciudad = root.GetProperty("name").GetString() ?? "Samaipata"
            };

            dto.Condicion = NormalizarCondicion(dto.Condicion);

            await _cache.SetStringAsync(CacheKey, JsonSerializer.Serialize(dto),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30) });
            _logger.LogInformation("Clima actualizado: {Temp}°C, {Condicion}", dto.Temperatura, dto.Condicion);

            return dto;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error consultando OpenWeatherMap");
            var fallback = GetMockClima();
            await _cache.SetStringAsync(CacheKey, JsonSerializer.Serialize(fallback),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) });
            return fallback;
        }
    }

    public async Task<ClimaExtendidoDto> GetClimaExtendidoAsync()
    {
        var cached = await _cache.GetStringAsync(CacheKeyExtendido);
        if (!string.IsNullOrEmpty(cached))
            return JsonSerializer.Deserialize<ClimaExtendidoDto>(cached)!;

        try
        {
            // Open-Meteo API (gratis, sin API key)
            var url = $"https://api.open-meteo.com/v1/forecast?latitude={Lat}&longitude={Lon}&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m,precipitation_probability&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=America%2FLa_Paz&forecast_days=4";
            var response = await _httpClient.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Open-Meteo respondió {StatusCode}", response.StatusCode);
                return GetMockExtendido();
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var actual = new ClimaActualDto
            {
                Temperatura = root.GetProperty("current").GetProperty("temperature_2m").GetDouble(),
                SensacionTermica = root.GetProperty("current").GetProperty("apparent_temperature").GetDouble(),
                Humedad = root.GetProperty("current").GetProperty("relative_humidity_2m").GetInt32(),
                Viento = root.GetProperty("current").GetProperty("wind_speed_10m").GetDouble(),
                ProbabilidadLluvia = root.GetProperty("current").TryGetProperty("precipitation_probability", out var pp)
                    ? pp.GetDouble()
                    : 0,
                UltimaActualizacion = DateTime.UtcNow,
                Ciudad = "Samaipata"
            };

            var weatherCode = root.GetProperty("current").GetProperty("weather_code").GetInt32();
            var weatherInfo = GetWeatherInfo(weatherCode);
            actual.Condicion = weatherInfo.condicion;
            actual.Descripcion = weatherInfo.descripcion;
            actual.Icono = weatherInfo.icono;

            var pronostico = new List<PronosticoDiaDto>();
            var daily = root.GetProperty("daily");
            var fechas = daily.GetProperty("time").EnumerateArray().ToList();
            var tempMax = daily.GetProperty("temperature_2m_max").EnumerateArray().ToList();
            var tempMin = daily.GetProperty("temperature_2m_min").EnumerateArray().ToList();
            var dailyCodes = daily.GetProperty("weather_code").EnumerateArray().ToList();
            var dailyPP = daily.TryGetProperty("precipitation_probability_max", out var ppMax)
                ? ppMax.EnumerateArray().ToList()
                : new List<JsonElement>();

            // Saltar hoy (índice 0), tomar los próximos 3 días
            for (int i = 1; i <= 3 && i < fechas.Count; i++)
            {
                var fecha = DateTime.Parse(fechas[i].GetString()!);
                var code = dailyCodes[i].GetInt32();
                var info = GetWeatherInfo(code);
                var probLluvia = i < dailyPP.Count ? dailyPP[i].GetDouble() : 0;

                pronostico.Add(new PronosticoDiaDto
                {
                    Fecha = fecha,
                    TempMax = tempMax[i].GetDouble(),
                    TempMin = tempMin[i].GetDouble(),
                    Condicion = info.condicion,
                    Icono = info.icono,
                    ProbabilidadLluvia = probLluvia
                });
            }

            var resultado = new ClimaExtendidoDto
            {
                Actual = actual,
                Pronostico3Dias = pronostico
            };

            await _cache.SetStringAsync(CacheKeyExtendido, JsonSerializer.Serialize(resultado),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6) });
            return resultado;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error consultando Open-Meteo");
            var fallback = GetMockExtendido();
            await _cache.SetStringAsync(CacheKeyExtendido, JsonSerializer.Serialize(fallback),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30) });
            return fallback;
        }
    }

    private static (string condicion, string descripcion, string icono) GetWeatherInfo(int code) => code switch
    {
        0 => ("Despejado", "cielo despejado", "☀️"),
        1 or 2 => ("Parcialmente nublado", "nubes dispersas", "⛅"),
        3 => ("Nublado", "cielo cubierto", "☁️"),
        45 or 48 => ("Niebla", "niebla o neblina", "🌫️"),
        51 or 53 or 55 => ("Llovizna", "llovizna ligera", "🌦️"),
        61 or 63 or 65 => ("Lluvia", "lluvia moderada", "🌧️"),
        80 or 81 or 82 => ("Chubascos", "lluvia intensa", "⛈️"),
        95 => ("Tormenta", "tormenta eléctrica", "⚡"),
        96 or 99 => ("Tormenta con granizo", "tormenta con granizo", "🌨️"),
        _ => ("Desconocido", "condición desconocida", "🌡️")
    };

    private static string NormalizarCondicion(string condicion) => condicion.ToLower() switch
    {
        "clear" => "Despejado",
        "clouds" => "Nublado",
        "rain" => "Lluvia",
        "drizzle" => "Llovizna",
        "thunderstorm" => "Tormenta",
        "snow" => "Nieve",
        "mist" or "fog" => "Niebla",
        "haze" => "Neblina",
        _ => condicion
    };

    private static ClimaActualDto GetMockClima() => new()
    {
        Temperatura = 22,
        SensacionTermica = 21,
        Humedad = 65,
        Viento = 3.5,
        Condicion = "Parcialmente nublado",
        Descripcion = "nubes dispersas",
        Icono = "⛅",
        ProbabilidadLluvia = 20,
        UltimaActualizacion = DateTime.UtcNow,
        Ciudad = "Samaipata"
    };

    private static ClimaExtendidoDto GetMockExtendido()
    {
        var hoy = DateTime.UtcNow.Date;
        return new ClimaExtendidoDto
        {
            Actual = GetMockClima(),
            Pronostico3Dias = new List<PronosticoDiaDto>
            {
                new() { Fecha = hoy.AddDays(1), TempMin = 14, TempMax = 26, Condicion = "Parcialmente nublado", Icono = "⛅", ProbabilidadLluvia = 30 },
                new() { Fecha = hoy.AddDays(2), TempMin = 15, TempMax = 24, Condicion = "Lluvia", Icono = "🌧️", ProbabilidadLluvia = 70 },
                new() { Fecha = hoy.AddDays(3), TempMin = 13, TempMax = 22, Condicion = "Despejado", Icono = "☀️", ProbabilidadLluvia = 10 },
            }
        };
    }
}

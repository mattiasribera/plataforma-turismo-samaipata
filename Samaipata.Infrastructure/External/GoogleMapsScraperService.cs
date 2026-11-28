using Samaipata.Application.Interfaces;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web;

namespace Samaipata.Infrastructure.External;

public class GoogleMapsScraperService : IGoogleMapsScraperService
{
    public async Task<GoogleMapsScraperResult> ScrapeAsync(string url)
    {
        string? locationHeader = null;
        double? lat = null;
        double? lng = null;
        string? nombre = null;
        string? finalUrl = null;
        string? html = null;

        try
        {
            var handler = new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false
            };

            using var client = new HttpClient(handler);
            client.Timeout = TimeSpan.FromSeconds(20);
            client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            client.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8");
            client.DefaultRequestHeaders.Add("Accept-Language", "es-ES,es;q=0.9,en;q=0.8");
            client.DefaultRequestHeaders.Add("Accept-Encoding", "gzip, deflate, br");
            client.DefaultRequestHeaders.Add("Sec-Fetch-Dest", "document");
            client.DefaultRequestHeaders.Add("Sec-Fetch-Mode", "navigate");
            client.DefaultRequestHeaders.Add("Sec-Fetch-Site", "none");
            client.DefaultRequestHeaders.Add("Sec-Fetch-User", "?1");
            client.DefaultRequestHeaders.Add("Upgrade-Insecure-Requests", "1");
            client.DefaultRequestHeaders.Add("DNT", "1");

            var currentUrl = url;
            HttpResponseMessage lastResponse = null!;

            for (var redirectCount = 0; redirectCount < 10; redirectCount++)
            {
                lastResponse = await client.GetAsync(currentUrl);

                if ((int)lastResponse.StatusCode is >= 300 and <= 399)
                {
                    var location = lastResponse.Headers.Location;
                    if (location == null)
                        return Fail(url, currentUrl, null, null, null, null, "Redirect 3xx sin header Location.");

                    if (!location.IsAbsoluteUri)
                        location = new Uri(new Uri(currentUrl), location);

                    locationHeader = location.ToString();
                    currentUrl = locationHeader;

                    var (latFromLoc, lngFromLoc) = ExtraerCoordenadas(locationHeader);
                    if (latFromLoc.HasValue && lngFromLoc.HasValue)
                    {
                        lat = latFromLoc;
                        lng = lngFromLoc;
                    }

                    lastResponse.Dispose();
                    continue;
                }

                break;
            }

            if (lastResponse == null)
                return Fail(url, currentUrl, locationHeader, lat, lng, nombre, "No se recibió respuesta del servidor.");

            finalUrl = lastResponse.RequestMessage?.RequestUri?.ToString() ?? currentUrl;
            var statusCode = (int)lastResponse.StatusCode;

            if (statusCode >= 200 && statusCode < 300)
            {
                html = await lastResponse.Content.ReadAsStringAsync();

                if (!lat.HasValue || !lng.HasValue)
                {
                    var uri = new Uri(finalUrl);
                    var (latUrl, lngUrl) = ExtraerCoordenadas(uri.Fragment.TrimStart('#'));
                    if (latUrl.HasValue && lngUrl.HasValue)
                    {
                        lat = latUrl;
                        lng = lngUrl;
                    }

                    if (!lat.HasValue)
                    {
                        var query = HttpUtility.ParseQueryString(uri.Query);
                        var latStr = query["lat"];
                        var lngStr = query["lng"];
                        if (!string.IsNullOrEmpty(latStr) && !string.IsNullOrEmpty(lngStr) &&
                            double.TryParse(latStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var qLat) &&
                            double.TryParse(lngStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var qLng))
                        {
                            lat = qLat;
                            lng = qLng;
                        }
                    }
                }

                if (!lat.HasValue || !lng.HasValue)
                {
                    var (latMeta, lngMeta) = ExtraerCoordenadasDesdeHtml(html);
                    if (latMeta.HasValue && lngMeta.HasValue)
                    {
                        lat = latMeta;
                        lng = lngMeta;
                    }
                }

                nombre = ExtraerNombreDesdeHtml(html);
            }

            if (!lat.HasValue || !lng.HasValue)
                return Fail(url, finalUrl ?? url, locationHeader, lat, lng, nombre, "No se pudieron extraer coordenadas.");

            return new GoogleMapsScraperResult
            {
                IsSuccess = true,
                Nombre = string.IsNullOrWhiteSpace(nombre) ? "Sin nombre" : nombre,
                Latitud = lat.Value,
                Longitud = lng.Value
            };
        }
        catch (TaskCanceledException)
        {
            return Fail(url, finalUrl ?? url, locationHeader, lat, lng, nombre, "La URL tardó demasiado en responder.");
        }
        catch (HttpRequestException ex)
        {
            return Fail(url, finalUrl ?? url, locationHeader, lat, lng, nombre, $"Error de conexión: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Fail(url, finalUrl ?? url, locationHeader, lat, lng, nombre, $"Error: {ex.Message}");
        }
    }

    private static GoogleMapsScraperResult Fail(string url, string? finalUrl, string? locationHeader,
        double? lat, double? lng, string? nombre, string extra)
    {
        var msg = DiagnosticMessage(url, finalUrl, locationHeader, lat, lng, nombre) + "\n" + extra;
        return new GoogleMapsScraperResult { IsSuccess = false, ErrorMessage = msg };
    }

    private static (double? lat, double? lng) ExtraerCoordenadas(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return (null, null);

        var match = Regex.Match(texto, @"@(-?\d{1,3}\.?\d*),(-?\d{1,3}\.?\d*)");
        if (match.Success)
        {
            if (double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) &&
                double.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lng))
                return (lat, lng);
        }

        var altMatch = Regex.Match(texto, @"!3d(-?\d+\.?\d*)!4d(-?\d+\.?\d*)");
        if (altMatch.Success)
        {
            if (double.TryParse(altMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var altLat) &&
                double.TryParse(altMatch.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var altLng))
                return (altLat, altLng);
        }

        return (null, null);
    }

    private static string? ExtraerNombreDesdeHtml(string html)
    {
        var ogMatch = Regex.Match(html,
            @"<meta\s+(?:[^>]*?\s+)?(?:property|name)=[""']og:title[""'][^>]+content=[""']([^""']+)[""']",
            RegexOptions.IgnoreCase);
        if (!ogMatch.Success)
        {
            ogMatch = Regex.Match(html,
                @"<meta\s+content=[""']([^""']+)[""'][^>]+(?:property|name)=[""']og:title[""']",
                RegexOptions.IgnoreCase);
        }
        if (ogMatch.Success)
        {
            var raw = HttpUtility.HtmlDecode(ogMatch.Groups[1].Value.Trim());
            var cleaned = LimpiarNombre(raw);
            if (!string.IsNullOrWhiteSpace(cleaned)) return cleaned;
        }

        var titleMatch = Regex.Match(html, @"<title[^>]*>([^<]+)</title>", RegexOptions.IgnoreCase);
        if (titleMatch.Success)
        {
            var raw = HttpUtility.HtmlDecode(titleMatch.Groups[1].Value.Trim());
            var cleaned = Regex.Replace(raw, @"\s*[-|–]\s*Google\s+Maps.*$", "", RegexOptions.IgnoreCase).Trim();
            if (!string.IsNullOrWhiteSpace(cleaned)) return cleaned;
        }

        return null;
    }

    private static string LimpiarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return string.Empty;
        var cleaned = nombre;
        cleaned = Regex.Replace(cleaned, @"\s*[-–·•,,]\s*Google\s+Maps.*$", "", RegexOptions.IgnoreCase).Trim();
        cleaned = Regex.Replace(cleaned, @"[-–·•,]\s*Google\s+Maps.*$", "", RegexOptions.IgnoreCase).Trim();
        cleaned = Regex.Replace(cleaned, @"\s*·\s*.+$", "").Trim();
        cleaned = Regex.Replace(cleaned, @"\s*-\s*.+$", "").Trim();
        if (cleaned.Contains('·'))
            cleaned = cleaned.Split('·')[0].Trim();
        return cleaned;
    }

    private static (double? lat, double? lng) ExtraerCoordenadasDesdeHtml(string html)
    {
        var latMatch = Regex.Match(html, @"<meta[^>]+itemprop=[""']latitude[""'][^>]+content=[""']([^""']+)[""']", RegexOptions.IgnoreCase);
        if (latMatch.Success &&
            double.TryParse(latMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var latMeta) &&
            Math.Abs(latMeta) <= 90)
        {
            var lngMatch = Regex.Match(html, @"<meta[^>]+itemprop=[""']longitude[""'][^>]+content=[""']([^""']+)[""']", RegexOptions.IgnoreCase);
            if (lngMatch.Success &&
                double.TryParse(lngMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lngMeta) &&
                Math.Abs(lngMeta) <= 180)
                return (latMeta, lngMeta);
        }

        var jsonMatch = Regex.Match(html, @"""latitude"":\s*""([^""]+)""");
        if (jsonMatch.Success &&
            double.TryParse(jsonMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var latJson))
        {
            var lngJsonMatch = Regex.Match(html, @"""longitude"":\s*""([^""]+)""");
            if (lngJsonMatch.Success &&
                double.TryParse(lngJsonMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lngJson))
                return (latJson, lngJson);
        }

        return (null, null);
    }

    private static string DiagnosticMessage(string url, string? finalUrl, string? locationHeader,
        double? lat, double? lng, string? nombre)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"URL original: {url}");
        if (!string.IsNullOrEmpty(locationHeader))
            sb.AppendLine($"Location header: {locationHeader}");
        sb.AppendLine($"URL final: {finalUrl}");
        sb.AppendLine($"Coords encontradas: lat={lat}, lng={lng}");
        sb.AppendLine($"Nombre encontrado: {(string.IsNullOrEmpty(nombre) ? "NO" : nombre)}");
        return sb.ToString();
    }
}

using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.Application;
using Samaipata.Application.Notifications;
using Samaipata.Infrastructure;

namespace Samaipata.Infrastructure.Workers;

public class AbcSyncWorker : BackgroundService
{
    private readonly ILogger<AbcSyncWorker> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IMediator _mediator;
    private readonly AbcSyncStatus _status;

    private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(45);

    private const string RutaFiltroTramos = "0007";
    private const string RutaFiltroRetenes = "07";

    private static readonly Dictionary<string, string> AbcTramoToZona = new()
    {
        { "SC08", "sc-la-guardia" },
        { "SC09", "la-guardia-el-torno" },
        { "SC10", "el-torno-angostura" },
        { "SC11", "angostura-bermejo" },
        { "SC12", "bermejo-cuevas" },
        { "SC13", "cuevas-samaipata" }
    };

    private static readonly Dictionary<string, (decimal Lat, decimal Lng)> ZonaCoordenadas = new()
    {
        { "sc-la-guardia", (Lat: -17.8000m, Lng: -63.1500m) },
        { "la-guardia-el-torno", (Lat: -17.9500m, Lng: -63.2500m) },
        { "el-torno-angostura", (Lat: -18.1000m, Lng: -63.3500m) },
        { "angostura-bermejo", (Lat: -18.2500m, Lng: -63.4500m) },
        { "bermejo-cuevas", (Lat: -18.4000m, Lng: -63.5500m) },
        { "cuevas-samaipata", (Lat: -18.5500m, Lng: -63.6500m) }
    };

    public AbcSyncWorker(
        ILogger<AbcSyncWorker> logger,
        IHttpClientFactory httpClientFactory,
        IServiceScopeFactory scopeFactory,
        IMediator mediator,
        AbcSyncStatus status)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _scopeFactory = scopeFactory;
        _mediator = mediator;
        _status = status;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "AbcSyncWorker iniciado: primer intento en {InitialDelay}, luego cada {Period} con backoff hasta {MaxDelay} (API ABC: transitabilidad.abc.gob.bo/api/v1/)",
            InitialDelay, AbcSyncBackoff.BaseDelay, AbcSyncBackoff.MaxDelay);

        var delay = InitialDelay;
        while (!stoppingToken.IsCancellationRequested)
        {
            _status.SetNextAttempt(DateTime.UtcNow + delay);
            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            var attemptUtc = DateTime.UtcNow;
            try
            {
                await SincronizarTramosAsync(stoppingToken);
                await SincronizarRetenesAsync(stoppingToken);

                if (_status.RecordSuccess(attemptUtc))
                    _logger.LogWarning("Sincronización con ABC restablecida");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("AbcSyncWorker cancelado");
                break;
            }
            catch (Exception ex)
            {
                var reason = AbcSyncFailureReason.FromException(ex);
                var reasonChanged = _status.RecordFailure(attemptUtc, reason);
                var failures = _status.ConsecutiveFailures;
                var nextDelay = AbcSyncBackoff.GetDelay(failures);

                if (IsExpectedSyncFailure(ex))
                {
                    // Log the exception details only when the failure state changes, to avoid flooding.
                    _logger.LogWarning(reasonChanged ? ex : null,
                        "Sincronización con ABC fallida: {Reason}. Fallos consecutivos: {Failures}. Próximo intento en {NextDelay}",
                        reason, failures, nextDelay);
                }
                else
                {
                    _logger.LogError(ex,
                        "Error durante la sincronización con ABC: {Reason}. Fallos consecutivos: {Failures}. Próximo intento en {NextDelay}",
                        reason, failures, nextDelay);
                }
            }

            delay = AbcSyncBackoff.GetDelay(_status.ConsecutiveFailures);
        }
    }

    private static bool IsExpectedSyncFailure(Exception ex) =>
        ex is AbcSyncException or HttpRequestException or TaskCanceledException or TimeoutException or JsonException;

    /// <summary>
    /// Returns the response body, or throws <see cref="AbcSyncException"/> when ABC answers with an
    /// error status or its captcha gate instead of data.
    /// </summary>
    private static async Task<string> ReadAbcResponseAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var body = await response.Content.ReadAsStringAsync(ct);
        // A successful data payload is a JSON array; a JSON object mentioning the captcha is the gate.
        var isCaptchaGate = body.TrimStart().StartsWith('{') && AbcSyncFailureReason.IsCaptchaChallenge(body);
        if (!response.IsSuccessStatusCode || isCaptchaGate)
            throw new AbcSyncException(AbcSyncFailureReason.FromResponse(response.StatusCode, body), response.StatusCode);
        return body;
    }

    /// <summary>Syncs the route 7 sections from ABC; internal for tests.</summary>
    internal async Task SincronizarTramosAsync(CancellationToken ct)
    {
        _logger.LogInformation("Iniciando sincronización de tramos con ABC (Ruta 0007 - Santa Cruz → Samaipata)...");

        var client = _httpClientFactory.CreateClient("AbcApi");
        var response = await client.GetAsync("data", ct);
        var json = await ReadAbcResponseAsync(response, ct);
        var tramosAbc = JsonSerializer.Deserialize<List<AbcTramoDto>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (tramosAbc == null || tramosAbc.Count == 0)
        {
            _logger.LogWarning("La API de ABC devolvió datos vacíos para tramos");
            return;
        }

        _logger.LogInformation("Recibidos {Total} registros de tramos de la ABC", tramosAbc.Count);

        var tramosRuta07 = tramosAbc
            .Where(t => t.Ruta?.Trim() == RutaFiltroTramos)
            .GroupBy(t => t.Tramo?.Trim())
            .ToDictionary(g => g.Key!, g => g.ToList());

        _logger.LogInformation("Filtrados {Total} tramos únicos para ruta {Ruta}", tramosRuta07.Count, RutaFiltroTramos);

        if (tramosRuta07.Count == 0)
        {
            _logger.LogInformation("No hay datos de tramos para la ruta {Ruta}", RutaFiltroTramos);
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // ═══════════════════════════════════════════════════════════════════
        // TRANSACCIÓN ATÓMICA: Previene "mapa en blanco" ante timeouts
        // ═══════════════════════════════════════════════════════════════════
        await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);

        try
        {
            var estado = await GetOrCreateEstadoAsync(dbContext, ct);
            var tramosActuales = ParseTramosJson(estado.TramosJson);

            var hayCambios = false;
            var mensajesDetalle = new List<string>();
            var cambiosRegistrados = new List<string>();
            var incidentesProcesados = 0;

            foreach (var (tramoKey, registrosTramo) in tramosRuta07)
            {
                if (string.IsNullOrWhiteSpace(tramoKey)) continue;

                if (!AbcTramoToZona.TryGetValue(tramoKey, out var zona))
                {
                    _logger.LogDebug("Tramo ABC '{Tramo}' no tiene mapeo a zona interna", tramoKey);
                    continue;
                }

                // ═══════════════════════════════════════════════════════════════
                // OVERRIDE MANUAL: Si un humano tomó control, ignorar a la ABC
                // ═══════════════════════════════════════════════════════════════
                if (estado.TieneOverrideManual 
                    && estado.OverrideExpira.HasValue 
                    && DateTime.UtcNow < estado.OverrideExpira.Value
                    && (estado.OverrideZona == zona || estado.OverrideZona == null))
                {
                    _logger.LogDebug(
                        "OVERRIDE ACTIVO en {Zona}: Ignorando datos ABC hasta {Expiracion}", 
                        zona, estado.OverrideExpira.Value);
                    continue;  // El humano tiene el control — no tocar este tramo
                }

                var primerRegistro = registrosTramo.FirstOrDefault();
                var codigoEstado = primerRegistro?.Estado?.CodigoEstado;
                var nuevoNivel = TraducirEstadoANivelAlerta(codigoEstado);
                var mensajeConcatenado = ConcatenarDescripciones(registrosTramo);
                var eventosConcatenados = ConcatenarEventos(registrosTramo);
                var clima = primerRegistro?.Evento?.DescripcionEvento ?? string.Empty;

                // ═══════════════════════════════════════════════════════════
                // ACTUALIZAR ESTADO DE TRAMOS (con respeto a Override Manual)
                // ═══════════════════════════════════════════════════════════
                
                // Verificar si hay override activo para esta zona o general
                var tieneOverrideZona = estado.OverrideEstaActivo 
                    && estado.OverrideZona == zona 
                    && estado.OverrideNivel.HasValue;
                var tieneOverrideGeneral = estado.OverrideEstaActivo 
                    && estado.OverrideZona == null 
                    && estado.OverrideNivel.HasValue;
                
                var nivelABCAplicar = nuevoNivel;
                
                // Si hay override, la ABC no puede bajar el nivel por debajo del override
                if (tieneOverrideZona && nuevoNivel < (int)estado.OverrideNivel!.Value)
                {
                    nivelABCAplicar = (int)estado.OverrideNivel!.Value;
                    _logger.LogInformation(
                        "OVERRIDE ACTIVO: {Zona} tiene override nivel {OverrideNivel} - ABC nivel {NivelABC} ignorado. Expira: {Expiracion}",
                        zona, estado.OverrideNivel.Value, nuevoNivel, estado.OverrideExpira);
                }
                
                if (!tramosActuales.ContainsKey(zona))
                {
                    tramosActuales[zona] = new TramoData
                    {
                        NivelAlerta = nivelABCAplicar,  // int
                        Mensaje = mensajeConcatenado
                    };
                    hayCambios = true;
                    _logger.LogInformation("Nuevo tramo: {Zona} ({Tramo}) -> Nivel {Nivel}: {Mensaje}",
                        zona, tramoKey, nivelABCAplicar, mensajeConcatenado);
                }
                else
                {
                    var tramoActual = tramosActuales[zona];
                    var nivelCambio = (int)tramoActual.NivelAlerta != nivelABCAplicar;
                    var mensajeCambio = tramoActual.Mensaje != mensajeConcatenado;

                    if (nivelCambio || mensajeCambio)
                    {
                        var nivelAnterior = tramoActual.NivelAlerta;
                        var nivelNuevo = nivelABCAplicar;
                        _logger.LogInformation("🔄 [{Zona}] Nivel cambio: {Anterior} → {Nuevo}", zona, nivelAnterior, nivelNuevo);
                        tramoActual.NivelAlerta = nivelABCAplicar;  // int
                        tramoActual.Mensaje = mensajeConcatenado;

                        hayCambios = true;

                        if (nivelCambio)
                        {
                            cambiosRegistrados.Add($"[{zona}] {tramoKey}: {nivelAnterior} → {nivelNuevo}");
                        }

                        mensajesDetalle.Add($"[{zona}] {tramoKey}: {mensajeConcatenado}");
                        _logger.LogInformation("Cambio en tramo: {Zona} ({Tramo}) -> Nivel {NivelAnterior} → {NivelNuevo}",
                            zona, tramoKey, nivelAnterior, nivelNuevo);
                    }
                }

                // ═══════════════════════════════════════════════════════════
                // UPSERT DE INCIDENTES con llave compuesta (Ruta + Tramo)
                // ═══════════════════════════════════════════════════════════
                if (ZonaCoordenadas.TryGetValue(zona, out var coords))
                {
                    // Llave única: Ruta + Tramo (no HashCode para evitar colisiones)
                    var llaveUnica = $"{RutaFiltroTramos}:{tramoKey}";
                    
                    var incidenteExistente = await dbContext.IncidentesCarretera
                        .FirstOrDefaultAsync(i => i.Ruta == RutaFiltroTramos && i.Tramo == tramoKey, ct);

                    if (nuevoNivel >= 2)
                    {
                        // ══ INSERT OR UPDATE ══
                        if (incidenteExistente == null)
                        {
                            // INSERT: Nuevo incidente activo
                            var incidente = new IncidenteCarretera
                            {
                                Ruta = RutaFiltroTramos,
                                Tramo = tramoKey,
                                Zona = zona,
                                Latitud = coords.Lat,
                                Longitud = coords.Lng,
                                Sector = primerRegistro?.DescripcionSector ?? zona,
                                ProgInicio = primerRegistro?.InicioSeccion ?? string.Empty,
                                NivelAlerta = (int)nuevoNivel,
                                Estado = codigoEstado ?? "A",
                                Evento = eventosConcatenados,
                                Clima = clima,
                                Descripcion = mensajeConcatenado,
                                FechaIncidente = DateTime.UtcNow,  // UTC
                                FechaActualizacion = DateTime.UtcNow,  // UTC
                                Fuente = "ABC-Sync",
                                IdRegistroAbc = tramoKey.GetHashCode()  // Solo para referencia, no es PK
                            };

                            dbContext.IncidentesCarretera.Add(incidente);
                            incidentesProcesados++;
                            _logger.LogInformation("UPSERT: Nuevo incidente [{Llave}] -> Nivel {Nivel}, Evento: {Evento}",
                                llaveUnica, nuevoNivel, eventosConcatenados);
                        }
                        else
                        {
                            // UPDATE: Solo si cambió algo (evitar updates innecesarios)
                            var cambioNivel = incidenteExistente.NivelAlerta != (int)nuevoNivel;
                            var cambioEstado = incidenteExistente.Estado != (codigoEstado ?? "A");
                            var cambioEvento = incidenteExistente.Evento != eventosConcatenados;

                            if (cambioNivel || cambioEstado || cambioEvento)
                            {
                                incidenteExistente.NivelAlerta = (int)nuevoNivel;
                                incidenteExistente.Estado = codigoEstado ?? "A";
                                incidenteExistente.Evento = eventosConcatenados;
                                incidenteExistente.Descripcion = mensajeConcatenado;
                                incidenteExistente.FechaActualizacion = DateTime.UtcNow;  // UTC
                                incidentesProcesados++;
                                _logger.LogInformation("UPSERT: Actualizado [{Llave}] -> Nivel {Nivel}",
                                    llaveUnica, nuevoNivel);
                            }
                        }
                    }
                    else if (nuevoNivel == 1 && incidenteExistente != null)
                    {
                        // ══ RESOLVER INCIDENTE (marcar como libre, NO borrar) ══
                        // Nunca borramos - el historial es valioso para analytics
                        incidenteExistente.NivelAlerta = 1;  // NivelAlerta.Libre
                        incidenteExistente.Estado = "A";
                        incidenteExistente.Evento = "Libre";
                        incidenteExistente.FechaActualizacion = DateTime.UtcNow;  // UTC
                        incidenteExistente.Descripcion = "Tramo libre - sin incidentes reportados";
                        _logger.LogInformation("UPSERT: Resuelto [{Llave}] -> Nivel Libre", llaveUnica);
                    }
                }
            }

            // ═══════════════════════════════════════════════════════════
            // GUARDAR CAMBIOS DENTRO DE LA TRANSACCIÓN
            // ═══════════════════════════════════════════════════════════
            if (hayCambios || incidentesProcesados > 0)
            {
                estado.TramosJson = JsonSerializer.Serialize(tramosActuales);
                
                // Calcular nivel general (máximo de todos los tramos)
                var maxNivelTramos = (NivelAlerta)tramosActuales.Values.Max(t => (int)t.NivelAlerta);
                
                // ═══════════════════════════════════════════════════════════
                // APLICAR OVERRIDE MANUAL AL NIVEL GENERAL
                // El admin puede haber establecido un nivel más alto que el ABC
                // ═══════════════════════════════════════════════════════════
                if (estado.OverrideEstaActivo && estado.OverrideNivel.HasValue)
                {
                    // Si el override es más crítico que el de ABC, respetarlo
                    if (estado.OverrideNivel.Value > maxNivelTramos)
                    {
                        estado.NivelAlerta = estado.OverrideNivel.Value;
                        estado.MensajeDetalle = $"[OVERRIDE {estado.OverridePor}] " 
                            + (string.IsNullOrEmpty(estado.MensajeDetalle) ? "Intervención manual activa" : estado.MensajeDetalle);
                        
                        _logger.LogInformation(
                            "OVERRIDE GLOBAL: Nivel override {OverrideNivel} > nivel ABC {NivelABC}. Manteniendo override hasta {Expiracion}",
                            estado.OverrideNivel.Value, maxNivelTramos, estado.OverrideExpira);
                    }
                    else
                    {
                        estado.NivelAlerta = maxNivelTramos;
                    }
                    
                    // Limpiar override si ya no es necesario
                    if (maxNivelTramos >= estado.OverrideNivel.Value && estado.OverrideExpira <= DateTime.UtcNow.AddMinutes(5))
                    {
                        estado.TieneOverrideManual = false;
                        estado.OverridePor = null;
                        estado.OverrideFecha = null;
                        estado.OverrideExpira = null;
                        estado.OverrideNivel = null;
                        estado.OverrideZona = null;
                        _logger.LogInformation("OVERRIDE EXPIRADO: Limpiando campos de override manual");
                    }
                }
                else
                {
                    estado.NivelAlerta = maxNivelTramos;
                }
                
                estado.FechaActualizacion = DateTime.UtcNow;  // UTC
                estado.ActualizadoPor = "ABC-Sync";

                if (cambiosRegistrados.Count > 0)
                {
                    estado.MensajeDetalle = string.Join("; ", cambiosRegistrados);
                }
                else if (mensajesDetalle.Count > 0)
                {
                    estado.MensajeDetalle = string.Join("; ", mensajesDetalle);
                }

                // SaveChanges dentro de la transacción
                await dbContext.SaveChangesAsync(ct);
                
                // Confirmar transacción atómicamente
                await transaction.CommitAsync(ct);
                
                _logger.LogInformation("SYNC COMMIT: Tramos={TramosCambiados}, Incidentes={Incidentes}, NivelFinal={Nivel}. UTC={UtcNow}",
                    hayCambios, incidentesProcesados, estado.NivelAlerta, DateTime.UtcNow);

                // Drop the 30 s legacy status cache (GET api/carretera), as PUT estado does.
                await scope.ServiceProvider.GetRequiredService<IEstadoCarreteraCache>().RemoveAsync();
                await _mediator.Publish(new CarreteraCacheInvalidatedNotification(), ct);

                var responseDto = MapToResponseDto(estado);
            }
            else
            {
                // Sin cambios: rollback (no hay nada que guardar)
                await transaction.RollbackAsync(ct);
                _logger.LogInformation("Sin cambios en tramos para ruta {Ruta}. Última actualización: {Fecha} UTC",
                    RutaFiltroTramos, estado.FechaActualizacion);
            }
        }
        catch (Exception ex)
        {
            // ══ ROLLBACK TOTAL ante cualquier error ══
            // Esto evita el "mapa en blanco" - los datos anteriores se mantienen
            await transaction.RollbackAsync(ct);
            _logger.LogError(ex, "ERROR en transacción SYNC: Rollback ejecutado. Datos anteriores conservados.");
            throw;
        }
    }

    private async Task SincronizarRetenesAsync(CancellationToken ct)
    {
        _logger.LogInformation("Iniciando sincronización de retenes con ABC...");

        var client = _httpClientFactory.CreateClient("AbcApi");
        var response = await client.GetAsync("retenes", ct);
        var json = await ReadAbcResponseAsync(response, ct);
        var retenesAbc = JsonSerializer.Deserialize<List<AbcRetenDto>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (retenesAbc == null || retenesAbc.Count == 0)
        {
            _logger.LogWarning("La API de ABC devolvió datos vacíos para retenes");
            return;
        }

        _logger.LogInformation("Recibidos {Total} registros de retenes", retenesAbc.Count);

        var retenesRuta07 = retenesAbc
            .Where(r => r.Ruta?.Trim() == RutaFiltroRetenes)
            .ToList();

        _logger.LogInformation("Filtrados {Total} retenes para ruta {Ruta}", retenesRuta07.Count, RutaFiltroRetenes);

        if (retenesRuta07.Count == 0)
        {
            _logger.LogInformation("No hay retenes para la ruta {Ruta}", RutaFiltroRetenes);
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var hayCambios = false;
        var nuevosCount = 0;
        var actualizadosCount = 0;

        foreach (var retenAbc in retenesRuta07)
        {
            var existente = await dbContext.PuntosReferenciaAbc
                .FirstOrDefaultAsync(p => p.AbcId == retenAbc.IdReten, ct);

            var vigente = retenAbc.Vigente == 1;
            var lat = decimal.TryParse(retenAbc.Latitud, out var latVal) ? latVal : 0m;
            var lng = decimal.TryParse(retenAbc.Longitud, out var lngVal) ? lngVal : 0m;

            if (existente == null)
            {
                var punto = new PuntoReferenciaAbc
                {
                    AbcId = retenAbc.IdReten,
                    Nombre = retenAbc.Reten?.Trim() ?? $"Reten {retenAbc.IdReten}",
                    Tipo = DetectarTipoReten(retenAbc.Reten),
                    Tramo = retenAbc.Tramo?.Trim(),
                    Ruta = retenAbc.Ruta?.Trim(),
                    Vigente = vigente,
                    Latitud = lat,
                    Longitud = lng,
                    FotoUrl = string.IsNullOrWhiteSpace(retenAbc.Foto) ? null : retenAbc.Foto,
                    UltimaSincronizacion = DateTime.UtcNow
                };

                dbContext.PuntosReferenciaAbc.Add(punto);
                nuevosCount++;
                hayCambios = true;
                _logger.LogInformation("Nuevo reten: {Nombre} (tramo={Tramo}, lat={Lat}, lng={Lng})",
                    punto.Nombre, punto.Tramo, lat, lng);
            }
            else if (existente.Vigente != vigente ||
                     existente.Latitud != lat ||
                     existente.Longitud != lng)
            {
                existente.Vigente = vigente;
                existente.Latitud = lat;
                existente.Longitud = lng;
                existente.UltimaSincronizacion = DateTime.UtcNow;

                if (!string.IsNullOrWhiteSpace(retenAbc.Foto))
                {
                    existente.FotoUrl = retenAbc.Foto;
                }

                actualizadosCount++;
                hayCambios = true;
                _logger.LogInformation("Reten actualizado: {Nombre} (vigente={Vigente})",
                    existente.Nombre, vigente);
            }
        }

        if (hayCambios)
        {
            await dbContext.SaveChangesAsync(ct);
            _logger.LogInformation("Retenes sincronizados: {Nuevos} nuevos, {Actualizados} actualizados",
                nuevosCount, actualizadosCount);

            await _mediator.Publish(new CarreteraCacheInvalidatedNotification(), ct);

            var retenesActualizados = await dbContext.PuntosReferenciaAbc
                .Where(p => p.Ruta == RutaFiltroRetenes && p.Vigente)
                .Select(p => new
                {
                    p.Id,
                    p.AbcId,
                    p.Nombre,
                    p.Tipo,
                    p.Latitud,
                    p.Longitud,
                    p.Vigente
                })
                .ToListAsync(ct);

        }
        else
        {
            _logger.LogInformation("Sin cambios en retenes para ruta {Ruta}", RutaFiltroRetenes);
        }
    }

    private static TipoPuntoReferencia DetectarTipoReten(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return TipoPuntoReferencia.Reten;

        var n = nombre.ToUpperInvariant();

        if (n.Contains("PEAJE")) return TipoPuntoReferencia.Peaje;
        if (n.Contains("SURTIDOR") || n.Contains("GASOLINERA") || n.Contains("COMBUSTIBLE"))
            return TipoPuntoReferencia.Gasolinera;

        return TipoPuntoReferencia.Reten;
    }

    private static int TraducirEstadoANivelAlerta(string? codigoEstado)
    {
        if (string.IsNullOrWhiteSpace(codigoEstado))
            return (int)NivelAlerta.Libre;

        var codigo = codigoEstado.Trim().ToUpperInvariant();

        return codigo switch
        {
            "D" => (int)NivelAlerta.Cerrado,
            "B" => (int)NivelAlerta.Precaucion,
            _ => (int)NivelAlerta.Libre
        };
    }

    private static string ConcatenarDescripciones(IEnumerable<AbcTramoDto> tramos)
    {
        var descripciones = tramos
            .Where(t => !string.IsNullOrWhiteSpace(t.Estado?.DescripcionEstado))
            .Select(t => t.Estado!.DescripcionEstado!.Trim())
            .Distinct()
            .ToList();

        return descripciones.Count > 0
            ? string.Join("; ", descripciones)
            : string.Empty;
    }

    private static string ConcatenarEventos(IEnumerable<AbcTramoDto> tramos)
    {
        var eventos = tramos
            .Where(t => !string.IsNullOrWhiteSpace(t.Evento?.DescripcionEvento))
            .Select(t => t.Evento!.DescripcionEvento!.Trim())
            .Distinct()
            .ToList();

        return eventos.Count > 0
            ? string.Join("; ", eventos)
            : "Sin eventos";
    }

    private static async Task<EstadoCarretera> GetOrCreateEstadoAsync(ApplicationDbContext ctx, CancellationToken ct)
    {
        var estado = await ctx.EstadoCarretera.FirstOrDefaultAsync(ct);

        if (estado == null)
        {
            estado = new EstadoCarretera { Id = 1, NivelAlerta = NivelAlerta.Libre };
            ctx.EstadoCarretera.Add(estado);
            try
            {
                await ctx.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                ctx.ChangeTracker.Clear();
                estado = await ctx.EstadoCarretera.FirstOrDefaultAsync(ct)
                         ?? new EstadoCarretera { Id = 1, NivelAlerta = NivelAlerta.Libre };
            }
        }

        return estado;
    }

    private static Dictionary<string, TramoData> ParseTramosJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new Dictionary<string, TramoData>();

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, TramoData>>(json)
                   ?? new Dictionary<string, TramoData>();
        }
        catch
        {
            return new Dictionary<string, TramoData>();
        }
    }

    private static EstadoCarreteraResponseDto MapToResponseDto(EstadoCarretera e)
    {
        var tramos = ParseTramosJson(e.TramosJson);
        var zonaIds = new[]
        {
            "sc-la-guardia", "la-guardia-el-torno", "el-torno-angostura",
            "angostura-bermejo", "bermejo-cuevas", "cuevas-samaipata"
        };

        var tramosDto = zonaIds.Select(zona => new TramoEstadoDto
        {
            Zona = zona,
            NivelAlerta = tramos.ContainsKey(zona) ? tramos[zona].NivelAlerta : 1,
            Mensaje = tramos.ContainsKey(zona) ? tramos[zona].Mensaje : null
        }).ToList();

        return new EstadoCarreteraResponseDto
        {
            NivelAlertaGeneral = (int)e.NivelAlerta,
            MensajeGeneral = e.MensajeDetalle,
            FechaActualizacion = e.FechaActualizacion,
            ActualizadoPor = e.ActualizadoPor,
            Tramos = tramosDto
        };
    }
}

public class TramoData
{
    public int NivelAlerta { get; set; } = 1;
    public string? Mensaje { get; set; }
}

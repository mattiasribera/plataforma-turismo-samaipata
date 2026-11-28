using MediatR;
using Microsoft.Extensions.Logging;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;

namespace Samaipata.Application.Handlers;

public class GetOfflineBundleQueryHandler : IRequestHandler<GetOfflineBundleQuery, OfflineBundleDto>
{
    private readonly IOfflineBundleReader _reader;
    private readonly ILogger<GetOfflineBundleQueryHandler> _logger;

    public GetOfflineBundleQueryHandler(IOfflineBundleReader reader, ILogger<GetOfflineBundleQueryHandler> logger)
    {
        _reader = reader;
        _logger = logger;
    }

    public async Task<OfflineBundleDto> Handle(GetOfflineBundleQuery request, CancellationToken cancellationToken)
    {
        var zona = request.Zona;
        var esTodas = string.Equals(zona, "todas", StringComparison.OrdinalIgnoreCase);
        var zonaLower = esTodas ? null : zona.ToLower();

        var atractivos = await _reader.GetAtractivosAsync(zonaLower);
        var servicios = await _reader.GetServiciosAsync(zonaLower);
        var alertas = await _reader.GetAlertasActivasAsync(zonaLower);

        // Images for the Service Worker precache
        var imagenesPrecache = new List<string>();
        foreach (var a in atractivos)
            imagenesPrecache.AddRange(a.Imagenes.Select(i => i.Url));
        foreach (var s in servicios)
            imagenesPrecache.AddRange(s.Imagenes.Select(i => i.Url));

        _logger.LogInformation(
            "Bundle offline generado - Zona: {Zona}, Atractivos: {A}, Servicios: {S}, Alertas: {Al}, Imagenes: {I}",
            zona, atractivos.Count, servicios.Count, alertas.Count, imagenesPrecache.Count);

        return new OfflineBundleDto
        {
            Zona = zona,
            GeneradoEn = DateTime.UtcNow,
            Version = 1,
            Atractivos = atractivos.Select(OfflineMapping.ToAtractivo).ToList(),
            Servicios = servicios.Select(OfflineMapping.ToServicio).ToList(),
            Alertas = alertas.Select(OfflineMapping.ToAlerta).ToList(),
            ImagenesPrecache = imagenesPrecache.Distinct().ToList()
        };
    }
}

/// <summary>Entity to DTO mapping for the offline bundle.</summary>
public static class OfflineMapping
{
    public static OfflineAtractivoDto ToAtractivo(Atractivo a) => new()
    {
        Id = a.Id,
        Nombre = a.Nombre,
        Slug = a.Slug,
        Descripcion = a.Descripcion,
        DescripcionLarga = a.DescripcionLarga,
        Imagenes = a.Imagenes?.OrderBy(i => i.Orden).Select(i => new ImagenReadDto
        {
            Id = i.Id,
            Url = i.Url,
            PublicId = i.PublicId,
            Orden = i.Orden,
            EsPrincipal = i.EsPrincipal
        }).ToList() ?? new List<ImagenReadDto>(),
        Ubicacion = a.Ubicacion == null ? null : new UbicacionReadDto
        {
            Id = a.Ubicacion.Id,
            Nombre = a.Ubicacion.Nombre,
            Slug = a.Ubicacion.Slug,
            Latitud = a.Ubicacion.Latitud,
            Longitud = a.Ubicacion.Longitud,
            Direccion = a.Ubicacion.Direccion,
            CreatedAt = a.Ubicacion.CreatedAt,
            UpdatedAt = a.Ubicacion.UpdatedAt,
        },
        Categoria = a.Categoria == null ? null : new CategoriaReadDto
        {
            Id = a.Categoria.Id,
            Nombre = a.Categoria.Nombre,
            Slug = a.Categoria.Slug,
            Tipo = a.Categoria.Tipo,
            Icono = a.Categoria.Icono,
            Color = a.Categoria.Color,
            OrdenDisplay = a.Categoria.OrdenDisplay,
            EsActiva = a.Categoria.EsActiva,
        },
        CategoriaId = a.CategoriaId,
        UbicacionId = a.UbicacionId,
        Direccion = a.Direccion ?? a.Ubicacion?.Direccion,
        WhatsApp = a.WhatsApp,
        AtractivoEtiquetas = a.AtractivoEtiquetas?
            .Where(ae => ae.Etiqueta != null && !ae.IsDeleted)
            .Select(ae => ae.Etiqueta!.Nombre)
            .ToList() ?? new List<string>(),
        PrecioAproximado = a.PrecioAproximado,
        Dificultad = a.Dificultad,
        EsPatrimonio = a.EsPatrimonio,
        EsDestacado = a.EsDestacado,
        EsActivo = a.EsActivo,
        Latitud = a.Latitud ?? a.Ubicacion?.Latitud,
        Longitud = a.Longitud ?? a.Ubicacion?.Longitud,
        MejorEpoca = a.MejorEpoca,
        DiasAbiertoJsonRaw = a.DiasAbiertoJson,
        // Operating status: tourists need it before losing signal
        NotaCierre = a.NotaCierre
    };

    public static ServicioReadDto ToServicio(Servicio s) => new()
    {
        Id = s.Id,
        Nombre = s.Nombre,
        Slug = s.Slug,
        Descripcion = s.Descripcion ?? string.Empty,
        Subcategoria = s.Subcategoria,
        UbicacionId = s.UbicacionId,
        CategoriaId = s.CategoriaId,
        Imagenes = s.Imagenes?.OrderBy(i => i.Orden).Select(i => new ImagenReadDto
        {
            Id = i.Id,
            Url = i.Url,
            PublicId = i.PublicId,
            Orden = i.Orden,
            EsPrincipal = i.EsPrincipal
        }).ToList() ?? new List<ImagenReadDto>(),
        Ubicacion = s.Ubicacion == null ? null : new UbicacionSlimDto
        {
            Id = s.Ubicacion.Id,
            Nombre = s.Ubicacion.Nombre,
            Latitud = s.Ubicacion.Latitud,
            Longitud = s.Ubicacion.Longitud,
            Direccion = s.Ubicacion.Direccion
        },
        Categoria = s.Categoria == null ? null : new CategoriaSlimDto
        {
            Id = s.Categoria.Id,
            Nombre = s.Categoria.Nombre,
            Slug = s.Categoria.Slug
        },
        PrecioDesde = s.PrecioDesde,
        PrecioHasta = s.PrecioHasta,
        HorarioAtencion = s.HorarioAtencion,
        EsActivo = s.EsActivo,
        EsDestacado = s.EsDestacado,
        Direccion = s.Direccion ?? s.Ubicacion?.Direccion,
        WhatsApp = s.WhatsApp,
        Telefono = s.Telefono,
        Latitud = s.Latitud ?? s.Ubicacion?.Latitud,
        Longitud = s.Longitud ?? s.Ubicacion?.Longitud
    };

    public static AlertaReadDto ToAlerta(AlertaLocal a) => new()
    {
        Id = a.Id,
        Titulo = a.Titulo,
        Descripcion = a.Descripcion,
        Tipo = a.Tipo.ToString(),
        TipoValor = (int)a.Tipo,
        Severidad = a.Severidad.ToString(),
        SeveridadValor = (int)a.Severidad,
        ZonaAfectada = a.ZonaAfectada,
        FechaInicio = a.FechaInicio,
        FechaFin = a.FechaFin,
        Activa = a.Activa,
        CreadaPor = a.CreadaPor,
        CreatedAt = a.CreatedAt
    };
}

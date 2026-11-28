using System.Text.RegularExpressions;
using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;

namespace Samaipata.Application.Handlers;

public class SearchQueryHandler : IRequestHandler<SearchQuery, List<SearchResultDto>>
{
    private readonly ISearchReadService _reader;

    public SearchQueryHandler(ISearchReadService reader) => _reader = reader;

    public async Task<List<SearchResultDto>> Handle(SearchQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Q) || request.Q.Trim().Length < 2)
            return new List<SearchResultDto>();

        var q = request.Q.Trim();

        var atractivos = await _reader.FindAtractivosAsync(q);
        var servicios = await _reader.FindServiciosAsync(q);

        // Pure read: the web searches as the visitor types, so a finished search is recorded only when the web
        // reports it (RegistrarBusquedaCommand, POST /api/buscar/log).
        var atractivosResults = atractivos.Select(a => ToResult(a, "Atractivo", q));
        var serviciosResults = servicios.Select(s => ToResult(s, "Servicio", q));

        return atractivosResults.Concat(serviciosResults)
            .OrderByDescending(r => r.Relevancia)
            .ThenBy(r => r.Titulo)
            .Take(request.Limit)
            .ToList();
    }

    private static SearchResultDto ToResult(SearchHit hit, string tipo, string q)
    {
        var scoreNombre = hit.Nombre.Contains(q, StringComparison.OrdinalIgnoreCase) ? 3 : 0;
        var scoreDesc = hit.Descripcion != null && hit.Descripcion.Contains(q, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        return new SearchResultDto
        {
            Id = hit.Id,
            Tipo = tipo,
            Titulo = hit.Nombre,
            Snippet = BuildSnippet(hit.Descripcion, q),
            Relevancia = scoreNombre + scoreDesc,
            Slug = hit.Slug
        };
    }

    private static string BuildSnippet(string? description, string query)
    {
        if (string.IsNullOrWhiteSpace(description))
            return "Sin descripción disponible.";

        var idx = description.IndexOf(query, StringComparison.OrdinalIgnoreCase);

        if (idx < 0)
        {
            return description.Length <= 120
                ? description
                : description[..120] + "...";
        }

        var start = Math.Max(0, idx - 40);
        var length = 80;
        var end = Math.Min(description.Length, start + length);
        var snippet = description[start..end];

        if (start > 0) snippet = "..." + snippet;
        if (end < description.Length) snippet += "...";

        return Regex.Replace(snippet, Regex.Escape(query),
            m => $"<mark>{m.Value}</mark>",
            RegexOptions.IgnoreCase);
    }
}

/// <summary>
/// Records a finished search reported by the web. The recording is the purpose of the request, so it is awaited
/// on the request's scope; the recorders normalize the term and log and swallow their own errors.
/// </summary>
public class RegistrarBusquedaHandler : IRequestHandler<RegistrarBusquedaCommand>
{
    private readonly IBusquedaRegistroService _conResultados;
    private readonly IBusquedaFallidaService _sinResultados;

    public RegistrarBusquedaHandler(IBusquedaRegistroService conResultados, IBusquedaFallidaService sinResultados)
    {
        _conResultados = conResultados;
        _sinResultados = sinResultados;
    }

    public Task Handle(RegistrarBusquedaCommand request, CancellationToken cancellationToken) =>
        request.ResultadosCount > 0
            ? _conResultados.RegistrarAsync(request.Termino, request.ResultadosCount)
            : _sinResultados.RegistrarBusquedaAsync(request.Termino);
}

public class GetSearchStatsQueryHandler : IRequestHandler<GetSearchStatsQuery, BusquedaStatsDto>
{
    private const int MinLimit = 1;
    private const int MaxLimit = 50;

    private readonly ISearchStatsReadService _stats;

    public GetSearchStatsQueryHandler(ISearchStatsReadService stats)
    {
        _stats = stats;
    }

    public async Task<BusquedaStatsDto> Handle(GetSearchStatsQuery request, CancellationToken cancellationToken)
    {
        var limit = Math.Clamp(request.Limit, MinLimit, MaxLimit);

        // Sequential: both queries share the scoped DbContext.
        var topBusquedas = await _stats.GetTopBusquedasAsync(limit);
        var topSinResultados = await _stats.GetTopSinResultadosAsync(limit);

        return new BusquedaStatsDto
        {
            TopBusquedas = topBusquedas,
            TopSinResultados = topSinResultados
        };
    }
}

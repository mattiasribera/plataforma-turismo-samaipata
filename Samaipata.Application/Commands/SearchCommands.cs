using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

/// <summary>Public search over atractivos and servicios. The controller trims the query and clamps the limit.</summary>
public record SearchQuery(string Q, int Limit) : IRequest<List<SearchResultDto>>;

/// <summary>
/// Records one finished public search reported by the web (result selected, Enter, or a zero-result search left
/// alone): <paramref name="ResultadosCount"/> &gt; 0 goes to the searches with results, 0 to the failed searches.
/// </summary>
public record RegistrarBusquedaCommand(string Termino, int ResultadosCount) : IRequest;

/// <summary>Search statistics (EditorOrAbove). The limit is accepted but unused.</summary>
public record GetSearchStatsQuery(int Limit) : IRequest<BusquedaStatsDto>;

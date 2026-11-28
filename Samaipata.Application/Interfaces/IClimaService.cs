using Samaipata.Application.DTOs;

namespace Samaipata.Application.Interfaces;

/// <summary>Port for current weather and the 3-day forecast for Samaipata.</summary>
public interface IClimaService
{
    Task<ClimaActualDto> GetClimaSamaipataAsync();
    Task<ClimaExtendidoDto> GetClimaExtendidoAsync();
}

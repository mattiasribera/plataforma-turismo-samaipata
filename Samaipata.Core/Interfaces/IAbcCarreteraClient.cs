namespace Samaipata.Core.Interfaces;

public interface IAbcCarreteraClient
{
    Task<object?> GetEstadoAsync();
    Task<object?> GetGeoJsonRuta7Async();
}

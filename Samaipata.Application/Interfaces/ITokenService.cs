using Samaipata.Core.Entities;

namespace Samaipata.Application.Interfaces;

/// <summary>Port for issuing access tokens for authenticated users.</summary>
public interface ITokenService
{
    /// <summary>Creates a signed access token for the given user.</summary>
    /// <param name="usuario">The authenticated user.</param>
    /// <returns>The serialized token.</returns>
    string CreateToken(Usuario usuario);
}

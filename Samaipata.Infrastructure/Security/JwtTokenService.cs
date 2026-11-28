using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Security;

/// <summary>
/// Issues HS256 JWTs signed with <c>Jwt:Key</c>, for <c>Jwt:Issuer</c>/<c>Jwt:Audience</c>, expiring after
/// <c>Jwt:ExpiryHours</c> (default 24). Configuration is read on every call.
/// </summary>
public sealed class JwtTokenService : ITokenService
{
    private readonly IConfiguration _config;

    /// <summary>Creates the service.</summary>
    /// <param name="config">Application configuration holding the <c>Jwt</c> section.</param>
    public JwtTokenService(IConfiguration config)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    /// <inheritdoc />
    public string CreateToken(Usuario usuario)
    {
        var jwtKeyValue = _config["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key no está configurada.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKeyValue));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Name, usuario.Nombre),
            new Claim(ClaimTypes.Role, usuario.Rol.ToString())
        };

        var expiryHours = _config.GetValue<double>("Jwt:ExpiryHours", 24);
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(expiryHours),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

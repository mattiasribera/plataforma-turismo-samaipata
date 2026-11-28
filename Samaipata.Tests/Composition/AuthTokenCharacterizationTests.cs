using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Samaipata.Application.Commands;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Characterizes the login token end-to-end (LoginCommand through MediatR against the in-memory database):
/// the token must be accepted by the API's own JwtBearer validation parameters and carry the same claims,
/// issuer, audience and lifetime that the login flow has always issued.
/// </summary>
public sealed class AuthTokenCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    // BCrypt hash (work factor 12) of "Characterize-123!", produced by the pre-refactor BCrypt.Net-Next call.
    private const string Password = "Characterize-123!";

    private readonly SamaipataApiFactory _factory;

    public AuthTokenCharacterizationTests(SamaipataApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_IssuesTokenAcceptedByApiValidation_WithTheSameClaims()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = $"characterize-{Guid.NewGuid():N}@samaipata.test",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password, workFactor: 12),
            Nombre = "Characterization User",
            Rol = UserRole.SuperAdmin,
            EsActivo = true,
        };

        using (var seedScope = _factory.Services.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
        }

        using var scope = _factory.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var before = DateTime.UtcNow;

        var response = await mediator.Send(new LoginCommand(usuario.Email.ToUpperInvariant(), Password));

        response.Email.Should().Be(usuario.Email);
        response.Rol.Should().Be("SuperAdmin");

        var parameters = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme).TokenValidationParameters;
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(response.Token, parameters, out var validated);

        var jwt = (JwtSecurityToken)validated;
        jwt.Header.Alg.Should().Be("HS256");
        jwt.Issuer.Should().Be(configuration["Jwt:Issuer"]);
        jwt.Audiences.Should().Equal(configuration["Jwt:Audience"]);
        var expiryHours = configuration.GetValue<double>("Jwt:ExpiryHours", 24);
        jwt.ValidTo.Should().BeCloseTo(before.AddHours(expiryHours), TimeSpan.FromSeconds(30));

        jwt.Claims.Select(c => c.Type).Should().BeEquivalentTo(
            "sub", "email", "jti",
            "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name",
            "http://schemas.microsoft.com/ws/2008/06/identity/claims/role",
            "exp", "iss", "aud");
        jwt.Subject.Should().Be(usuario.Id.ToString());
        jwt.Claims.Single(c => c.Type == "email").Value.Should().Be(usuario.Email);
        Guid.TryParse(jwt.Id, out _).Should().BeTrue();
        principal.FindFirst(ClaimTypes.Name)!.Value.Should().Be(usuario.Nombre);
        principal.IsInRole("SuperAdmin").Should().BeTrue();
    }

    [Fact]
    public async Task Login_WithWrongPassword_IsRejected()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = $"characterize-{Guid.NewGuid():N}@samaipata.test",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password, workFactor: 12),
            Nombre = "Characterization User",
            EsActivo = true,
        };

        using (var seedScope = _factory.Services.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
        }

        using var scope = _factory.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var send = () => mediator.Send(new LoginCommand(usuario.Email, "wrong-password"));

        await send.Should().ThrowAsync<UnauthorizedAccessException>();
    }
}

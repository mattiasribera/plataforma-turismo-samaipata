using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Samaipata.API.Controllers;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Characterizes every place where the API controllers hash passwords: user creation and password reset in
/// UsuariosController (over the real pipeline, InMemory database) and the Development-only hash-password helper
/// in AuthController. Stored hashes must stay BCrypt with work factor 12 and keep working with the login flow.
/// </summary>
public sealed class PasswordHashingCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private const string BcryptWorkFactor12Prefix = "$2a$12$";

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public PasswordHashingCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateUser_StoresBcryptWorkFactor12Hash_ThatLogsIn()
    {
        var email = $"create-{Guid.NewGuid():N}@samaipata.test";
        const string password = "Created-Pass-1";

        var response = await SendAsSuperAdminAsync(HttpMethod.Post, "/api/usuarios",
            new { email, password, nombre = "Created User", rol = "Editor" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        using (var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
        {
            json.RootElement.TryGetProperty("passwordHash", out _).Should().BeFalse();
        }

        var stored = await FindUserAsync(email);
        stored.PasswordHash.Should().StartWith(BcryptWorkFactor12Prefix);
        BCrypt.Net.BCrypt.Verify(password, stored.PasswordHash).Should().BeTrue();
        BCrypt.Net.BCrypt.Verify("wrong-password", stored.PasswordHash).Should().BeFalse();

        var login = await LoginAsync(email, password);
        login.Email.Should().Be(email);
    }

    [Fact]
    public async Task UpdateUser_WithNuevaPassword_RehashesWithWorkFactor12_WithoutIt_KeepsHash()
    {
        var email = $"update-{Guid.NewGuid():N}@samaipata.test";
        var created = await SendAsSuperAdminAsync(HttpMethod.Post, "/api/usuarios",
            new { email, password = "Original-Pass-1", nombre = "Update User", rol = "Editor" });
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var original = await FindUserAsync(email);

        var keep = await SendAsSuperAdminAsync(HttpMethod.Put, $"/api/usuarios/{original.Id}",
            new { nombre = "Renamed", rol = "Editor", esActivo = true, nuevaPassword = "   " });
        keep.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await FindUserAsync(email)).PasswordHash.Should().Be(original.PasswordHash);

        var change = await SendAsSuperAdminAsync(HttpMethod.Put, $"/api/usuarios/{original.Id}",
            new { nombre = "Renamed", rol = "Editor", esActivo = true, nuevaPassword = "Changed-Pass-2" });
        change.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var updated = await FindUserAsync(email);
        updated.PasswordHash.Should().StartWith(BcryptWorkFactor12Prefix).And.NotBe(original.PasswordHash);
        BCrypt.Net.BCrypt.Verify("Changed-Pass-2", updated.PasswordHash).Should().BeTrue();
        BCrypt.Net.BCrypt.Verify("Original-Pass-1", updated.PasswordHash).Should().BeFalse();
        (await LoginAsync(email, "Changed-Pass-2")).Email.Should().Be(email);
    }

    [Fact]
    public async Task HashPasswordEndpoint_OutsideDevelopment_Returns404()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/hash-password", new { password = "Some-Pass-123" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public void HashPasswordAction_InDevelopment_ReturnsBcryptWorkFactor12Hash_AndRejectsShortPasswords()
    {
        var controller = CreateAuthController();
        var env = Mock.Of<IWebHostEnvironment>(e => e.EnvironmentName == Environments.Development);

        var ok = HashPassword(controller, new HashPasswordRequest { Password = "Long-Enough-1" }, env)
            .Should().BeOfType<OkObjectResult>().Subject;
        var hash = (string)ok.Value!.GetType().GetProperty("hash")!.GetValue(ok.Value)!;
        hash.Should().StartWith(BcryptWorkFactor12Prefix);
        BCrypt.Net.BCrypt.Verify("Long-Enough-1", hash).Should().BeTrue();

        HashPassword(controller, new HashPasswordRequest { Password = "short" }, env)
            .Should().BeOfType<BadRequestObjectResult>();
    }

    // ── helpers ──────────────────────────────────────────────

    private AuthController CreateAuthController() =>
        new(Mock.Of<IMediator>(), new ConfigurationBuilder().Build(), NullLogger<AuthController>.Instance,
            new Samaipata.Infrastructure.Security.BcryptPasswordHasher());

    private IActionResult HashPassword(AuthController controller, HashPasswordRequest request, IWebHostEnvironment env) =>
        controller.HashPassword(request, env);

    private async Task<Usuario> FindUserAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Usuarios.AsNoTracking().SingleAsync(u => u.Email == email);
    }

    private async Task<Samaipata.Application.DTOs.LoginResponse> LoginAsync(string email, string password)
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new LoginCommand(email, password));
    }

    private async Task<HttpResponseMessage> SendAsSuperAdminAsync(HttpMethod method, string url, object body)
    {
        string token;
        using (var scope = _factory.Services.CreateScope())
        {
            token = scope.ServiceProvider.GetRequiredService<ITokenService>().CreateToken(new Usuario
            {
                Id = Guid.NewGuid(),
                Email = "superadmin@samaipata.test",
                Nombre = "Test SuperAdmin",
                Rol = UserRole.SuperAdmin,
                EsActivo = true,
            });
        }

        using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }
}

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace Samaipata.Tests;

[Collection("AuthTests")]
[Trait("Category", "LiveServer")]
public class AuthControllerIntegrationTests
{
    private const string BaseUrl = "http://localhost:50629";
    private readonly HttpClient _client = new();

    [Fact]
    public async Task Login_WithValidCredentials_Returns200AndSetsHttpOnlyCookie()
    {
        var response = await _client.PostAsJsonAsync($"{BaseUrl}/api/auth/login", new
        {
            email = "admin@test.com",
            password = "admin123"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadFromJsonAsync<LoginResponse>();
        content.Should().NotBeNull();
        content!.Email.Should().Be("admin@test.com");
        content.Nombre.Should().Be("Admin Test");
        content.Rol.Should().Be("SuperAdmin");
        content.EsActivo.Should().BeTrue();
        content.Token.Should().NotBeNullOrEmpty();

        response.Headers.Should().ContainKey("Set-Cookie");
        var setCookie = response.Headers.GetValues("Set-Cookie").FirstOrDefault();
        setCookie.Should().NotBeNull();
        setCookie!.Should().Contain("jwt=");
        setCookie.Should().Contain("httponly");
        setCookie.Should().Contain("secure");
        setCookie.Should().Contain("samesite=strict");
        setCookie.Should().Contain("path=/");
    }

    [Fact]
    public async Task Login_WithInvalidPassword_Returns401()
    {
        var response = await _client.PostAsJsonAsync($"{BaseUrl}/api/auth/login", new
        {
            email = "admin@test.com",
            password = "wrongpassword"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithNonExistentEmail_Returns401()
    {
        var response = await _client.PostAsJsonAsync($"{BaseUrl}/api/auth/login", new
        {
            email = "noexiste@test.com",
            password = "admin123"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithEmptyCredentials_Returns400()
    {
        var response = await _client.PostAsJsonAsync($"{BaseUrl}/api/auth/login", new
        {
            email = "",
            password = ""
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private record LoginResponse(
        string Email,
        string Nombre,
        string Rol,
        bool EsActivo,
        string? Token
    );
}

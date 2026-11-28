using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.Validators;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;

namespace Samaipata.Tests.Composition;

/// <summary>
/// The servicio write rules (formerly the API ServicioValidator, now the Create/Update command validators) must be
/// registered exactly once and keep rejecting invalid input both when resolved directly and through
/// POST /api/servicios (GlobalExceptionHandler shape, after the DTO DataAnnotations).
/// </summary>
public sealed class ServicioValidatorRegistrationTests : IClassFixture<SamaipataApiFactory>
{
    private readonly SamaipataApiFactory _factory;

    public ServicioValidatorRegistrationTests(SamaipataApiFactory factory) => _factory = factory;

    [Fact]
    public void CommandValidators_AreRegisteredOnce_AsScoped_AndTheSaveDtoHasNone()
    {
        _factory.CreateClient().Dispose();

        _factory.CapturedServices!
            .Where(d => d.ServiceType == typeof(IValidator<CreateServicioCommand>))
            .Should().ContainSingle()
            .Which.Should().Match<ServiceDescriptor>(d =>
                d.ImplementationType == typeof(CreateServicioCommandValidator) && d.Lifetime == ServiceLifetime.Scoped);
        _factory.CapturedServices!
            .Where(d => d.ServiceType == typeof(IValidator<UpdateServicioCommand>))
            .Should().ContainSingle()
            .Which.Should().Match<ServiceDescriptor>(d =>
                d.ImplementationType == typeof(UpdateServicioCommandValidator) && d.Lifetime == ServiceLifetime.Scoped);
        _factory.CapturedServices!.Should().NotContain(d => d.ServiceType == typeof(IValidator<ServicioSaveDto>));
    }

    [Fact]
    public void ResolvedValidators_RejectInvalidInput_WithTheSamePropertyNamesAndMessages()
    {
        using var scope = _factory.Services.CreateScope();
        var create = scope.ServiceProvider.GetRequiredService<IValidator<CreateServicioCommand>>();
        var update = scope.ServiceProvider.GetRequiredService<IValidator<UpdateServicioCommand>>();
        var expected = new[]
        {
            ("Nombre", "El nombre es obligatorio"),
            ("Telefono", "El teléfono solo debe contener números, espacios y el símbolo +"),
        };

        create.Validate(new CreateServicioCommand { Nombre = "", Slug = "x", Telefono = "abc" })
            .Errors.Select(e => (e.PropertyName, e.ErrorMessage)).Should().BeEquivalentTo(expected);
        update.Validate(new UpdateServicioCommand(Guid.NewGuid()) { Nombre = "", Slug = "x", Telefono = "abc" })
            .Errors.Select(e => (e.PropertyName, e.ErrorMessage)).Should().BeEquivalentTo(expected);
        create.Validate(new CreateServicioCommand { Nombre = new string('a', 101), Slug = "x" })
            .Errors.Select(e => e.ErrorMessage).Should().Equal("El nombre no puede superar los 100 caracteres");
        create.Validate(new CreateServicioCommand { Nombre = "Hostal", Slug = "hostal", Telefono = "+591 700" })
            .IsValid.Should().BeTrue();
        create.Validate(new CreateServicioCommand { Nombre = "Hostal", Slug = "hostal", Telefono = "  " })
            .IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task PostServicio_PhoneAcceptedByDataAnnotationsButNotByValidator_Returns400FromValidator()
    {
        string token;
        using (var scope = _factory.Services.CreateScope())
        {
            token = scope.ServiceProvider.GetRequiredService<ITokenService>().CreateToken(new Usuario
            {
                Id = Guid.NewGuid(), Email = "editor@samaipata.test", Nombre = "Editor", Rol = UserRole.Editor, EsActivo = true,
            });
        }

        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/servicios")
        {
            Content = JsonContent.Create(new { nombre = "Hostal Test", slug = "hostal-test", telefono = "(591) 700-1234" }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.EnumerateObject().Select(p => p.Name).Should().Equal("errors");
        json.RootElement.GetProperty("errors").GetProperty("Telefono").EnumerateArray()
            .Select(e => e.GetString()).Should().Equal("El teléfono solo debe contener números, espacios y el símbolo +");
    }
}

using System.Reflection;
using System.Security.Claims;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Samaipata.API.Controllers;
using Samaipata.API.DTOs;
using Samaipata.API.Validators;
using Samaipata.Application;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Repositories;
using Samaipata.Infrastructure.Security;
using Samaipata.Infrastructure.Services;

namespace Samaipata.Tests;

// The legacy routes are [Obsolete] on purpose; these tests exercise them as deprecated aliases.
#pragma warning disable CS0618

public class CarreteraStatusTests
{
    private const string StoredTramos = "{\"sc-la-guardia\":{\"NivelAlerta\":3,\"Mensaje\":\"Derrumbe\"}}";

    private sealed record Harness(
        ApplicationDbContext Context,
        CarreteraController Legacy,
        CarreteraV1Controller V1);

    private static async Task<Harness> CreateAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options, AnonymousCurrentUser.Instance);
        context.EstadoCarretera.Add(new EstadoCarretera
        {
            Id = 1,
            NivelAlerta = NivelAlerta.Cerrado,
            MensajeDetalle = "Cerrado por derrumbe",
            TramosJson = StoredTramos
        });
        await context.SaveChangesAsync();

        // Real MediatR pipeline and handlers over the InMemory context; caches and push are in-process doubles.
        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.EstadoCarretera).Returns(new EstadoCarreteraRepository(context));
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns<CancellationToken>(ct => context.SaveChangesAsync(ct));

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSamaipataApplication();
        services.AddSingleton(uow.Object);
        services.AddSingleton<IEstadoCarreteraCache>(
            new EstadoCarreteraCache(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))));
        services.AddSingleton<ICarreteraSummaryCache>(new CarreteraSummaryCache(new MemoryCache(new MemoryCacheOptions())));
        services.AddSingleton(Mock.Of<IPushNotificationService>());
        services.AddSingleton<IBackgroundWork, ScopedBackgroundWork>();
        services.AddSingleton(Mock.Of<ICacheService>()); // required by CachingBehavior; no Carretera query is cacheable
        var sender = services.BuildServiceProvider().GetRequiredService<ISender>();
        var validator = new UpdateEstadoCarreteraDtoValidator();

        var tramosValidator = new UpdateCarreteraTramosDtoValidator();

        var legacy = new CarreteraController(sender, validator, tramosValidator, NullLogger<CarreteraController>.Instance)
        {
            ControllerContext = NewControllerContext()
        };
        var v1 = new CarreteraV1Controller(sender, validator, tramosValidator)
        {
            ControllerContext = NewControllerContext()
        };

        return new Harness(context, legacy, v1);
    }

    private static ControllerContext NewControllerContext()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.Email, "jefe@test.bo"), new Claim(ClaimTypes.Role, "JefeTransito") }, "test"));
        return new ControllerContext { HttpContext = new DefaultHttpContext { User = user } };
    }

    private static async Task<EstadoCarretera> StoredAsync(ApplicationDbContext context)
    {
        context.ChangeTracker.Clear();
        return await context.EstadoCarretera.SingleAsync();
    }

    // ── Validation ───────────────────────────────────────────

    [Fact]
    public async Task LegacyPut_EmptyBody_Returns400AndLeavesStoredStateUnchanged()
    {
        var h = await CreateAsync();

        var result = await h.Legacy.UpdateEstado(new UpdateEstadoCarreteraDto());

        result.Result.Should().BeOfType<BadRequestObjectResult>()
            .Which.Value.Should().BeOfType<ValidationProblemDetails>()
            .Which.Errors.Should().ContainKey(nameof(UpdateEstadoCarreteraDto.NivelAlerta));
        var stored = await StoredAsync(h.Context);
        stored.NivelAlerta.Should().Be(NivelAlerta.Cerrado);
        stored.MensajeDetalle.Should().Be("Cerrado por derrumbe");
        stored.TramosJson.Should().Be(StoredTramos);
        stored.TieneOverrideManual.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(-1)]
    public async Task Put_NivelAlertaOutOfRange_Returns400OnBothRoutes(int nivel)
    {
        var h = await CreateAsync();
        var dto = new UpdateEstadoCarreteraDto { NivelAlerta = nivel, MensajeDetalle = "x" };

        (await h.Legacy.UpdateEstado(dto)).Result.Should().BeOfType<BadRequestObjectResult>();
        (await h.V1.UpdateEstado(dto)).Result.Should().BeOfType<BadRequestObjectResult>();

        (await StoredAsync(h.Context)).NivelAlerta.Should().Be(NivelAlerta.Cerrado);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Put_ValidNivel_OmittedTramosJson_PreservesStoredTramos(int nivel)
    {
        var h = await CreateAsync();

        var result = await h.V1.UpdateEstado(new UpdateEstadoCarreteraDto { NivelAlerta = nivel, MensajeDetalle = "ok" });

        result.Result.Should().BeOfType<OkObjectResult>();
        var stored = await StoredAsync(h.Context);
        stored.NivelAlerta.Should().Be((NivelAlerta)nivel);
        stored.TramosJson.Should().Be(StoredTramos);
    }

    [Fact]
    public async Task Put_ExplicitTramosJson_IsStored()
    {
        var h = await CreateAsync();
        const string tramos = "{\"bermejo-cuevas\":{\"NivelAlerta\":2,\"Mensaje\":null}}";

        await h.Legacy.UpdateEstado(new UpdateEstadoCarreteraDto { NivelAlerta = 2, TramosJson = tramos });

        (await StoredAsync(h.Context)).TramosJson.Should().Be(tramos);
    }

    // ── Canonical v1 routes behave like the legacy ones ──────

    [Fact]
    public async Task V1PutEstado_MatchesLegacyResult()
    {
        var legacy = await CreateAsync();
        var v1 = await CreateAsync();
        var dto = new UpdateEstadoCarreteraDto { NivelAlerta = 2, MensajeDetalle = "Precaución" };

        var a = (EstadoCarreteraDto)((OkObjectResult)(await legacy.Legacy.UpdateEstado(dto)).Result!).Value!;
        var b = (EstadoCarreteraDto)((OkObjectResult)(await v1.V1.UpdateEstado(dto)).Result!).Value!;

        b.Should().BeEquivalentTo(a, o => o.Excluding(x => x.FechaActualizacion));
    }

    [Fact]
    public async Task V1Tramos_GetAndPut_MatchLegacy()
    {
        var legacy = await CreateAsync();
        var v1 = await CreateAsync();
        var dto = new UpdateCarreteraTramosDto
        {
            Tramos = new() { new UpdateTramoEstadoDto { Zona = "bermejo-cuevas", NivelAlerta = 2, Mensaje = "Neblina" } },
            MensajeGeneral = "Precaución",
            ManualOverrideEnabled = true
        };

        var putA = (EstadoCarreteraResponseDto)((OkObjectResult)(await legacy.Legacy.UpdateTramos(dto)).Result!).Value!;
        var putB = (EstadoCarreteraResponseDto)((OkObjectResult)(await v1.V1.UpdateTramos(dto)).Result!).Value!;
        putB.Should().BeEquivalentTo(putA, o => o.Excluding(x => x.FechaActualizacion));

        var getA = (EstadoCarreteraResponseDto)((OkObjectResult)(await legacy.Legacy.GetEstadoConTramos()).Result!).Value!;
        var getB = (EstadoCarreteraResponseDto)((OkObjectResult)(await v1.V1.GetTramos()).Result!).Value!;
        getB.Should().BeEquivalentTo(getA, o => o.Excluding(x => x.FechaActualizacion));
    }

    [Fact]
    public void V1Writes_RequireRoadAdminPolicy()
    {
        foreach (var name in new[] { nameof(CarreteraV1Controller.UpdateEstado), nameof(CarreteraV1Controller.UpdateTramos) })
        {
            var method = typeof(CarreteraV1Controller).GetMethod(name)!;
            method.GetCustomAttribute<AuthorizeAttribute>()!.Policy.Should().Be("RoadAdmin");
            method.GetCustomAttribute<HttpPutAttribute>().Should().NotBeNull();
        }
    }

    // ── Legacy routes are deprecated aliases ─────────────────

    [Fact]
    public async Task LegacyRoutes_SendDeprecationAndSuccessorLinkHeaders()
    {
        var h = await CreateAsync();

        await h.Legacy.UpdateEstado(new UpdateEstadoCarreteraDto());
        var headers = h.Legacy.Response.Headers;

        headers["Deprecation"].ToString().Should().Be("true");
        headers["Link"].ToString().Should().Contain("</api/v1/carretera/estado>").And.Contain("successor-version");

        var h2 = await CreateAsync();
        await h2.Legacy.GetEstadoConTramos();
        h2.Legacy.Response.Headers["Deprecation"].ToString().Should().Be("true");
        h2.Legacy.Response.Headers["Link"].ToString().Should().Contain("</api/v1/carretera/tramos>");
    }

    [Fact]
    public async Task V1Routes_DoNotSendDeprecationHeader()
    {
        var h = await CreateAsync();

        await h.V1.GetTramos();

        h.V1.Response.Headers.ContainsKey("Deprecation").Should().BeFalse();
    }
}

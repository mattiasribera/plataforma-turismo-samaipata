using System.ComponentModel.DataAnnotations;
using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Moq;
using Samaipata.API.Controllers;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.Handlers;
using Samaipata.Application.Validators;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Repositories;
using Samaipata.Infrastructure.Security;

namespace Samaipata.Tests;

/// <summary>
/// Contactos vertical: controller authorization surface, handler behavior over a real EF repository
/// (InMemory), and DTO / command validation rules.
/// </summary>
public class ContactosControllerTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options, AnonymousCurrentUser.Instance);
    }

    private static IUnitOfWork CreateUnitOfWork(ApplicationDbContext context)
    {
        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.Contactos).Returns(new ContactoRepository(context));
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns<CancellationToken>(ct => context.SaveChangesAsync(ct));
        return uow.Object;
    }

    private static Task<Samaipata.Application.DTOs.ContactosPagedResponseDto> GetAll(
        ApplicationDbContext context, int page, int pageSize, string? search) =>
        new GetContactosHandler(CreateUnitOfWork(context))
            .Handle(new GetContactosQuery(page, pageSize, search), CancellationToken.None);

    private static Task<Samaipata.Application.DTOs.ContactoListItemDto> Create(
        ApplicationDbContext context, ContactoCreateDto dto) =>
        new CreateContactoHandler(CreateUnitOfWork(context))
            .Handle(new CreateContactoCommand(dto.Nombre, dto.Email, dto.Telefono, dto.Mensaje), CancellationToken.None);

    private static MethodInfo Action(string name) =>
        typeof(ContactosController).GetMethod(name, BindingFlags.Public | BindingFlags.Instance)!;

    // ── Authorization surface ──────────────────────────────

    [Fact]
    public void GetAll_RequiresEditorOrAbove_AndIsNotAnonymous()
    {
        var method = Action(nameof(ContactosController.GetAll));

        method.GetCustomAttributes<AllowAnonymousAttribute>().Should().BeEmpty();
        typeof(ContactosController).GetCustomAttributes<AllowAnonymousAttribute>().Should().BeEmpty();
        method.GetCustomAttributes<AuthorizeAttribute>()
            .Should().ContainSingle(a => a.Policy == "EditorOrAbove");
    }

    [Fact]
    public void Create_IsAnonymous_AndRateLimitedAsPublicEndpoint()
    {
        var method = Action(nameof(ContactosController.Create));

        method.GetCustomAttributes<AllowAnonymousAttribute>().Should().NotBeEmpty();
        method.GetCustomAttributes<EnableRateLimitingAttribute>()
            .Should().ContainSingle(a => a.PolicyName == "PublicEndpoints");
        method.GetParameters().Should().ContainSingle(p => p.ParameterType == typeof(ContactoCreateDto));
    }

    [Fact]
    public void Delete_RequiresEditorOrAbove()
    {
        var method = Action(nameof(ContactosController.Delete));

        method.GetCustomAttributes<AllowAnonymousAttribute>().Should().BeEmpty();
        method.GetCustomAttributes<AuthorizeAttribute>()
            .Should().ContainSingle(a => a.Policy == "EditorOrAbove");
    }

    // ── GET pagination / search ────────────────────────────

    [Fact]
    public async Task GetAll_ReturnsPagedDtos_NewestFirst()
    {
        using var context = CreateContext();
        var now = DateTime.UtcNow;
        for (var i = 0; i < 5; i++)
        {
            context.Contactos.Add(new Contacto
            {
                Nombre = $"Persona {i}",
                Email = $"p{i}@mail.com",
                CreatedAt = now.AddMinutes(i)
            });
        }
        await context.SaveChangesAsync();
        var body = await GetAll(context, page: 2, pageSize: 2, search: null);

        body.Total.Should().Be(5);
        body.Page.Should().Be(2);
        body.PageSize.Should().Be(2);
        body.Data.Select(c => c.Nombre).Should().Equal("Persona 2", "Persona 1");
        body.Data.Should().AllSatisfy(c => c.Fecha.Should().NotBe(default));
    }

    [Fact]
    public async Task GetAll_FiltersBySearchAcrossNombreEmailTelefono_CaseInsensitive()
    {
        using var context = CreateContext();
        context.Contactos.AddRange(
            new Contacto { Nombre = "Ana Pérez", Email = "ana@mail.com" },
            new Contacto { Nombre = "Luis", Email = "LUIS@Samaipata.bo" },
            new Contacto { Nombre = "Otro", Email = "otro@mail.com", Telefono = "70012345" });
        await context.SaveChangesAsync();
        (await GetAll(context, 1, 20, "ana")).Data.Should().ContainSingle(c => c.Nombre == "Ana Pérez");
        (await GetAll(context, 1, 20, "samaipata")).Data.Should().ContainSingle(c => c.Nombre == "Luis");
        (await GetAll(context, 1, 20, "70012")).Data.Should().ContainSingle(c => c.Nombre == "Otro");
        (await GetAll(context, 1, 20, "  ")).Total.Should().Be(3);
    }

    [Fact]
    public async Task GetAll_ClampsPageAndPageSize()
    {
        using var context = CreateContext();

        var big = await GetAll(context, page: 0, pageSize: 10_000, search: null);
        big.Page.Should().Be(1);
        big.PageSize.Should().Be(GetContactosQuery.MaxPageSize);

        var small = await GetAll(context, page: -3, pageSize: 0, search: null);
        small.Page.Should().Be(1);
        small.PageSize.Should().Be(1);
    }

    [Fact]
    public async Task GetAll_ExcludesSoftDeleted()
    {
        using var context = CreateContext();
        context.Contactos.AddRange(
            new Contacto { Nombre = "Visible", Email = "v@mail.com" },
            new Contacto { Nombre = "Borrado", Email = "b@mail.com", IsDeleted = true });
        await context.SaveChangesAsync();
        var body = await GetAll(context, 1, 20, null);

        body.Data.Should().ContainSingle(c => c.Nombre == "Visible");
    }

    // ── POST ───────────────────────────────────────────────

    [Fact]
    public async Task Create_PersistsOnlyDtoFields_AndReturnsDto()
    {
        using var context = CreateContext();
        var before = DateTime.UtcNow.AddSeconds(-1);

        var dto = await Create(context, new ContactoCreateDto
        {
            Nombre = "  Ana  ",
            Email = " ana@mail.com ",
            Telefono = "700",
            Mensaje = "Hola"
        });

        dto.Id.Should().NotBe(Guid.Empty);
        dto.Nombre.Should().Be("Ana");
        dto.Email.Should().Be("ana@mail.com");

        var saved = await context.Contactos.SingleAsync();
        saved.Id.Should().Be(dto.Id);
        saved.CreatedAt.Should().BeOnOrAfter(before);
        saved.IsDeleted.Should().BeFalse();
        saved.Telefono.Should().Be("700");
        saved.Mensaje.Should().Be("Hola");
    }

    [Fact]
    public async Task Create_StoresEmptyOptionalFieldsAsNull()
    {
        using var context = CreateContext();
        await Create(context, new ContactoCreateDto { Nombre = "", Email = "a@b.com", Telefono = " ", Mensaje = "" });

        var saved = await context.Contactos.SingleAsync();
        saved.Nombre.Should().BeEmpty();
        saved.Telefono.Should().BeNull();
        saved.Mensaje.Should().BeNull();
    }

    // ── DTO validation (enforced by [ApiController] model validation) ──

    private static List<ValidationResult> Validate(ContactoCreateDto dto)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void CreateDto_PublicFormPayload_IsValid()
    {
        Validate(new ContactoCreateDto { Nombre = "Ana", Email = "ana@mail.com", Telefono = "", Mensaje = "" })
            .Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void CreateDto_RejectsMissingOrInvalidEmail(string email)
    {
        Validate(new ContactoCreateDto { Email = email })
            .Should().Contain(r => r.MemberNames.Contains(nameof(ContactoCreateDto.Email)));
    }

    [Fact]
    public void CreateDto_RejectsOverlongFields()
    {
        var results = Validate(new ContactoCreateDto
        {
            Email = "a@b.com",
            Nombre = new string('x', 151),
            Telefono = new string('1', 31),
            Mensaje = new string('m', 2001)
        });

        results.SelectMany(r => r.MemberNames).Should().BeEquivalentTo(
            nameof(ContactoCreateDto.Nombre), nameof(ContactoCreateDto.Telefono), nameof(ContactoCreateDto.Mensaje));
    }

    // ── Command validator parity with the DTO DataAnnotations ──

    public static TheoryData<string?, string, string?, string?> ValidatorCases => new()
    {
        { "Ana", "ana@mail.com", "", "" },
        { null, "a@b.com", null, null },
        { "", "", null, null },
        { "  ", "  ", null, null },
        { null, "not-an-email", null, null },
        { null, "@mail.com", null, null },
        { null, "a@", null, null },
        { null, "a@b@c", null, null },
        { new string('x', 151), "a@b.com", new string('1', 31), new string('m', 2001) },
        { new string('x', 150), "a@b.com", new string('1', 30), new string('m', 2000) },
        { null, new string('a', 250) + "@b.co", null, null },
    };

    [Theory]
    [MemberData(nameof(ValidatorCases))]
    public void CommandValidator_MatchesDtoDataAnnotations(string? nombre, string email, string? telefono, string? mensaje)
    {
        // MVC model validation evaluates every attribute of a property (unlike Validator.TryValidateObject,
        // which stops after [Required]); the HTTP characterization tests pin that both messages are returned.
        var dto = new ContactoCreateDto { Nombre = nombre, Email = email, Telefono = telefono, Mensaje = mensaje };
        var dtoErrors = typeof(ContactoCreateDto).GetProperties()
            .SelectMany(p => p.GetCustomAttributes<ValidationAttribute>()
                .Select(a => a.GetValidationResult(p.GetValue(dto), new ValidationContext(dto) { MemberName = p.Name }))
                .Where(r => r != ValidationResult.Success)
                .Select(r => (p.Name, r!.ErrorMessage)))
            .OrderBy(e => e.Name).ThenBy(e => e.ErrorMessage)
            .ToList();

        var commandErrors = new CreateContactoCommandValidator()
            .Validate(new CreateContactoCommand(nombre, email, telefono, mensaje)).Errors
            .Select(e => (e.PropertyName, (string?)e.ErrorMessage))
            .OrderBy(e => e.PropertyName).ThenBy(e => e.Item2)
            .ToList();

        commandErrors.Should().Equal(dtoErrors);
    }

    [Fact]
    public async Task Delete_SoftDeletes_AndReturnsFalseWhenMissing()
    {
        using var context = CreateContext();
        var contacto = new Contacto { Nombre = "X", Email = "x@mail.com" };
        context.Contactos.Add(contacto);
        await context.SaveChangesAsync();
        var handler = new DeleteContactoHandler(CreateUnitOfWork(context));

        (await handler.Handle(new DeleteContactoCommand(contacto.Id), CancellationToken.None)).Should().BeTrue();
        (await handler.Handle(new DeleteContactoCommand(Guid.NewGuid()), CancellationToken.None)).Should().BeFalse();

        var stored = await context.Contactos.IgnoreQueryFilters().SingleAsync(c => c.Id == contacto.Id);
        stored.IsDeleted.Should().BeTrue();
        stored.DeletedAt.Should().NotBeNull();
    }
}

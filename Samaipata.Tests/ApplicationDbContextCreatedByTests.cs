using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Security;
using Xunit;

namespace Samaipata.Tests;

public class ApplicationDbContextCreatedByTests
{
    private sealed class FixedCurrentUser(string? email) : ICurrentUser
    {
        public string? Email { get; } = email;
    }

    private static ApplicationDbContext CreateContext(ICurrentUser currentUser)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options, currentUser);
    }

    private static Categoria NewCategoria(string? createdBy = null) =>
        new() { Id = Guid.NewGuid(), Nombre = "Test", Slug = $"test-{Guid.NewGuid():N}", CreatedBy = createdBy };

    [Fact]
    public async Task SaveChangesAsync_StampsCreatedBy_FromCurrentUser()
    {
        await using var context = CreateContext(new FixedCurrentUser("editor@samaipata.test"));
        var categoria = NewCategoria();

        context.Categorias.Add(categoria);
        await context.SaveChangesAsync();

        categoria.CreatedBy.Should().Be("editor@samaipata.test");
    }

    [Fact]
    public async Task SaveChangesAsync_LeavesCreatedByNull_ForAnonymousUser()
    {
        await using var context = CreateContext(AnonymousCurrentUser.Instance);
        var categoria = NewCategoria();

        context.Categorias.Add(categoria);
        await context.SaveChangesAsync();

        categoria.CreatedBy.Should().BeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_KeepsExplicitCreatedBy()
    {
        await using var context = CreateContext(new FixedCurrentUser("editor@samaipata.test"));
        var categoria = NewCategoria(createdBy: "seed");

        context.Categorias.Add(categoria);
        await context.SaveChangesAsync();

        categoria.CreatedBy.Should().Be("seed");
    }
}

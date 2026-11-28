using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Security;
using Xunit;

namespace Samaipata.Tests;

public class DemoContentSeederTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options, AnonymousCurrentUser.Instance);
    }

    [Fact]
    public async Task SeedAsync_AfterReferenceData_FillsAttractionsServicesAndApprovedReviews()
    {
        using var context = CreateContext();
        await DatabaseSeeder.SeedAsync(context);

        await DemoContentSeeder.SeedAsync(context);

        (await context.Atractivos.CountAsync()).Should().BeGreaterThanOrEqualTo(9);
        (await context.Servicios.CountAsync()).Should().BeGreaterThanOrEqualTo(12);
        var resenas = await context.Resenas.ToListAsync();
        resenas.Should().HaveCountGreaterThanOrEqualTo(30);
        resenas.Should().OnlyContain(r => r.EsAprobada && r.Puntuacion >= 1 && r.Puntuacion <= 5);
        (await context.Atractivos.Where(a => a.Latitud == null || a.Longitud == null).AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task SeedAsync_RunTwice_DoesNotDuplicate()
    {
        using var context = CreateContext();
        await DatabaseSeeder.SeedAsync(context);

        await DemoContentSeeder.SeedAsync(context);
        var atractivos = await context.Atractivos.CountAsync();
        var servicios = await context.Servicios.CountAsync();
        var resenas = await context.Resenas.CountAsync();

        await DemoContentSeeder.SeedAsync(context);

        (await context.Atractivos.CountAsync()).Should().Be(atractivos);
        (await context.Servicios.CountAsync()).Should().Be(servicios);
        (await context.Resenas.CountAsync()).Should().Be(resenas);
    }
}

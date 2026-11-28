using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Security;
using Xunit;

namespace Samaipata.Tests;

public class DatabaseSeederTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options, AnonymousCurrentUser.Instance);
    }

    [Theory]
    [InlineData("Development", true)]
    [InlineData("Testing", true)]
    [InlineData("Production", false)]
    [InlineData("Staging", false)]
    [InlineData("", false)]
    public void ShouldSeedTestUsers_OnlyDevelopmentAndTesting(string environment, bool expected)
    {
        DatabaseSeeder.ShouldSeedTestUsers(environment).Should().Be(expected);
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("TRUE", true)]
    [InlineData("1", true)]
    [InlineData("false", false)]
    [InlineData("0", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsDemoMode_OnlyExplicitTrue(string? flag, bool expected)
    {
        DatabaseSeeder.IsDemoMode(flag).Should().Be(expected);
    }

    [Fact]
    public async Task SeedAsync_WithoutTestUsers_CreatesNoAccounts()
    {
        using var context = CreateContext();

        await DatabaseSeeder.SeedAsync(context, seedTestUsers: false);

        (await context.Usuarios.AnyAsync()).Should().BeFalse();
        (await context.Categorias.AnyAsync()).Should().BeTrue();
    }

    [Fact]
    public async Task SeedAsync_WithTestUsers_CreatesTestAccounts()
    {
        using var context = CreateContext();

        await DatabaseSeeder.SeedAsync(context, seedTestUsers: true);

        var emails = await context.Usuarios.Select(u => u.Email).ToListAsync();
        emails.Should().Contain(["admin@test.com", "editor@test.com"]);
    }
}

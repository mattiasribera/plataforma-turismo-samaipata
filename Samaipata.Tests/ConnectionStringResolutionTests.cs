using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Samaipata.API.Composition;
using Xunit;

namespace Samaipata.Tests;

public class ConnectionStringResolutionTests
{
    private static IConfiguration Config(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(v => v.Key, v => (string?)v.Value))
            .Build();

    [Fact]
    public void Production_PrefersDatabaseUrlOverDefaultConnection()
    {
        var config = Config(
            ("DATABASE_URL", "postgresql://demo:secret@db.example.com/samaipata?sslmode=require"),
            ("ConnectionStrings:DefaultConnection", "Host=127.0.0.1;Database=local"));

        var result = PersistenceExtensions.ResolveConnectionString(config, isDevelopmentOrTesting: false);

        result.Should().Contain("Host=db.example.com").And.Contain("Database=samaipata").And.Contain("SSL Mode=Require");
    }

    [Fact]
    public void Production_WithoutDatabaseUrl_FallsBackToDefaultConnection()
    {
        var config = Config(("ConnectionStrings:DefaultConnection", "Host=127.0.0.1;Database=local"));

        PersistenceExtensions.ResolveConnectionString(config, isDevelopmentOrTesting: false)
            .Should().Be("Host=127.0.0.1;Database=local");
    }

    [Fact]
    public void Development_IgnoresDatabaseUrl()
    {
        var config = Config(
            ("DATABASE_URL", "postgresql://demo:secret@db.example.com/samaipata"),
            ("ConnectionStrings:DefaultConnection", "Host=127.0.0.1;Database=local"));

        PersistenceExtensions.ResolveConnectionString(config, isDevelopmentOrTesting: true)
            .Should().Be("Host=127.0.0.1;Database=local");
    }

    [Fact]
    public void NoConnectionConfigured_Throws()
    {
        var act = () => PersistenceExtensions.ResolveConnectionString(Config(), isDevelopmentOrTesting: false);

        act.Should().Throw<InvalidOperationException>();
    }
}

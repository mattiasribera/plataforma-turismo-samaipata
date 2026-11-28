using FluentAssertions;
using Samaipata.Infrastructure.Data;
using Xunit;

namespace Samaipata.Tests;

public class DatabaseMigratorTests
{
    private static readonly string[] Known = ["20261012041639_Baseline"];

    [Fact]
    public void Decide_EmptyDatabase_Migrates()
    {
        var action = DatabaseMigrator.Decide(appTablesExist: false, appliedMigrations: [], knownMigrations: Known);

        action.Should().Be(MigrationAction.Migrate);
    }

    [Fact]
    public void Decide_BaselinedDatabase_Migrates()
    {
        var action = DatabaseMigrator.Decide(appTablesExist: true, appliedMigrations: Known, knownMigrations: Known);

        action.Should().Be(MigrationAction.Migrate);
    }

    [Fact]
    public void Decide_AppTablesWithoutHistory_FailsAsLegacy()
    {
        var action = DatabaseMigrator.Decide(appTablesExist: true, appliedMigrations: [], knownMigrations: Known);

        action.Should().Be(MigrationAction.FailLegacyDatabase);
    }

    [Fact]
    public void Decide_AppTablesWithOnlyUnknownHistoryRows_FailsAsLegacy()
    {
        var applied = new[] { "20260329232628_InitialPostgresMasterPlan", "20260825013412_SimplifyEntityModel" };

        var action = DatabaseMigrator.Decide(appTablesExist: true, appliedMigrations: applied, knownMigrations: Known);

        action.Should().Be(MigrationAction.FailLegacyDatabase);
    }

    [Fact]
    public void Decide_BaselineRowAlongsideOldRows_Migrates()
    {
        var applied = new[] { "20260329232628_InitialPostgresMasterPlan", "20261012041639_Baseline" };

        var action = DatabaseMigrator.Decide(appTablesExist: true, appliedMigrations: applied, knownMigrations: Known);

        action.Should().Be(MigrationAction.Migrate);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("true", true)]
    [InlineData("1", true)]
    [InlineData("false", false)]
    [InlineData("FALSE", false)]
    [InlineData(" False ", false)]
    public void IsMigrationEnabled_DefaultsToOnUnlessExplicitlyFalse(string? value, bool expected)
    {
        DatabaseMigrator.IsMigrationEnabled(value).Should().Be(expected);
    }
}

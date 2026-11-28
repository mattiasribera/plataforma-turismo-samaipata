using FluentAssertions;
using Samaipata.API.Security;
using Xunit;

namespace Samaipata.Tests;

public class DevAuthBypassTests
{
    [Theory]
    [InlineData("Development", "true", true)]
    [InlineData("development", "TRUE", true)]
    [InlineData("Development", null, false)]
    [InlineData("Development", "", false)]
    [InlineData("Development", "false", false)]
    [InlineData("Development", "yes", false)]
    [InlineData("Production", null, false)]
    [InlineData("Testing", null, false)]
    [InlineData("Staging", "false", false)]
    public void IsEnabled_RequiresDevelopmentAndExplicitFlag(string environment, string? flag, bool expected)
    {
        DevAuthBypass.IsEnabled(environment, flag).Should().Be(expected);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Testing")]
    [InlineData("Staging")]
    public void EnsureAllowed_FlagOutsideDevelopment_Throws(string environment)
    {
        var act = () => DevAuthBypass.EnsureAllowed(environment, "true");

        act.Should().Throw<InvalidOperationException>().WithMessage("*DEV_AUTH_BYPASS*");
    }

    [Theory]
    [InlineData("Development", "true")]
    [InlineData("Development", null)]
    [InlineData("Production", null)]
    [InlineData("Production", "false")]
    public void EnsureAllowed_SafeCombinations_DoNotThrow(string environment, string? flag)
    {
        var act = () => DevAuthBypass.EnsureAllowed(environment, flag);

        act.Should().NotThrow();
    }
}

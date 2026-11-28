using FluentAssertions;
using Samaipata.API.Security;
using Xunit;

namespace Samaipata.Tests;

public class JwtKeyValidatorTests
{
    // Synthetic 48-character random-looking key; not a real secret.
    private const string StrongKey = "Qm9vdHN0cmFwVGVzdEtleU9ubHlOb3RVc2VkQW55d2hlcmU1";

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Validate_StrongKeyOutsideDevelopment_Passes(string environment)
    {
        JwtKeyValidator.Validate(StrongKey, environment).Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_MissingKey_FailsInEveryEnvironment(string? key)
    {
        JwtKeyValidator.Validate(key, "Production").Should().NotBeNull();
        JwtKeyValidator.Validate(key, "Development").Should().NotBeNull();
    }

    [Fact]
    public void Validate_ShortKeyInProduction_Fails()
    {
        JwtKeyValidator.Validate("tooShortKey123", "Production").Should().Contain("32");
    }

    [Theory]
    [InlineData("dev-secret-key-for-local-development-only")]
    [InlineData("super-secret-key-for-development-only-change-in-production")]
    [InlineData("e2e-test-secret-key-change-in-production-minimum-32-chars-long")]
    [InlineData("<generate with: openssl rand -base64 64 and paste here>")]
    [InlineData("CHANGEME-CHANGEME-CHANGEME-CHANGEME-1234")]
    [InlineData("your-secret-key-goes-here-and-must-be-long")]
    public void Validate_KnownOrPlaceholderKeyInProduction_Fails(string key)
    {
        JwtKeyValidator.Validate(key, "Production").Should().NotBeNull();
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Testing")]
    public void Validate_DevKeyInLocalEnvironments_Passes(string environment)
    {
        JwtKeyValidator.Validate("dev-secret-key-for-local-development-only", environment).Should().BeNull();
    }

    [Fact]
    public void EnsureValid_WeakKey_ThrowsWithoutLeakingTheKey()
    {
        const string weak = "dev-secret-key-for-local-development-only";

        var act = () => JwtKeyValidator.EnsureValid(weak, "Production");

        act.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("Jwt:Key").And.NotContain(weak);
    }

    [Fact]
    public void EnsureValid_StrongKey_ReturnsKey()
    {
        JwtKeyValidator.EnsureValid(StrongKey, "Production").Should().Be(StrongKey);
    }
}

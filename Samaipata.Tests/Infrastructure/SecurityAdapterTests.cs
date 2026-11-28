using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure.Security;

namespace Samaipata.Tests.Infrastructure;

public class BcryptPasswordHasherTests
{
    private readonly BcryptPasswordHasher _hasher = new();

    [Fact]
    public void Hash_ThenVerify_RoundTrips()
    {
        var hash = _hasher.Hash("s3cret-Pass");

        _hasher.Verify("s3cret-Pass", hash).Should().BeTrue();
        _hasher.Verify("other", hash).Should().BeFalse();
    }

    [Fact]
    public void Hash_UsesWorkFactor12()
    {
        _hasher.Hash("anything").Should().MatchRegex(@"^\$2[ab]\$12\$");
    }

    [Theory]
    // Generated independently (python bcrypt, cost 12) for "admin123": the hasher must keep accepting
    // hashes already stored in the database.
    [InlineData("$2a$12$RBs8PM1.n4F/5EGmmU/5VuJNQDHDOqULmC815VnS8Uf12sAh.OmMy")]
    [InlineData("$2b$12$5gcGqEPvM7QuxWYBPN7QFeZiRro7jj9zHRsQelbHE3BhPicAPmaom")]
    public void Verify_AcceptsExistingBcryptHashes(string existingHash)
    {
        _hasher.Verify("admin123", existingHash).Should().BeTrue();
        _hasher.Verify("admin124", existingHash).Should().BeFalse();
    }

    [Fact]
    public void Verify_WithMalformedHash_Throws_LikeBcryptDoes()
    {
        var verify = () => _hasher.Verify("admin123", "not-a-bcrypt-hash");

        verify.Should().Throw<Exception>();
    }
}

public class JwtTokenServiceTests
{
    private const string Key = "jwt-token-service-tests-signing-key-0123456789";

    private static IConfiguration Config(double? expiryHours = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = Key,
            ["Jwt:Issuer"] = "samaipata-issuer",
            ["Jwt:Audience"] = "samaipata-audience",
        };
        if (expiryHours is not null) values["Jwt:ExpiryHours"] = expiryHours.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static Usuario User() => new()
    {
        Id = Guid.NewGuid(),
        Email = "editor@samaipata.test",
        Nombre = "Editor Name",
        Rol = UserRole.Editor,
    };

    private static TokenValidationParameters ApiLikeParameters() => new()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = "samaipata-issuer",
        ValidAudience = "samaipata-audience",
        ClockSkew = TimeSpan.FromSeconds(30),
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
    };

    [Fact]
    public void CreateToken_IsAcceptedByApiValidation_AndCarriesTheLoginClaims()
    {
        var user = User();
        var before = DateTime.UtcNow;

        var token = new JwtTokenService(Config()).CreateToken(user);

        var principal = new JwtSecurityTokenHandler().ValidateToken(token, ApiLikeParameters(), out var validated);
        var jwt = (JwtSecurityToken)validated;
        jwt.Header.Alg.Should().Be(SecurityAlgorithms.HmacSha256);
        jwt.Subject.Should().Be(user.Id.ToString());
        jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Email).Value.Should().Be(user.Email);
        Guid.TryParse(jwt.Id, out _).Should().BeTrue();
        principal.FindFirst(ClaimTypes.Name)!.Value.Should().Be(user.Nombre);
        principal.IsInRole("Editor").Should().BeTrue();
        jwt.ValidTo.Should().BeCloseTo(before.AddHours(24), TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void CreateToken_HonoursConfiguredExpiry()
    {
        var before = DateTime.UtcNow;

        var token = new JwtTokenService(Config(expiryHours: 2)).CreateToken(User());

        new JwtSecurityTokenHandler().ReadJwtToken(token).ValidTo
            .Should().BeCloseTo(before.AddHours(2), TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void CreateToken_WithoutKey_Throws()
    {
        var config = new ConfigurationBuilder().Build();

        var create = () => new JwtTokenService(config).CreateToken(User());

        create.Should().Throw<InvalidOperationException>();
    }
}

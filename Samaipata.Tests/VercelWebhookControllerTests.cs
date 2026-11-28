using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Samaipata.API.Controllers;

namespace Samaipata.Tests;

public class VercelWebhookControllerTests
{
    private const string Secret = "test-webhook-secret";
    private const string Body = "{\"deployment\":{\"name\":\"samaipata-web\",\"state\":\"READY\",\"url\":\"x.vercel.app\"}}";

    // Vercel signs the raw body with HMAC-SHA1 and sends the lowercase hex digest
    // in x-vercel-signature: https://vercel.com/docs/webhooks/webhooks-api#securing-webhooks
    private static string Sign(string body, string secret)
    {
        using var hmac = new HMACSHA1(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
    }

    private static string SignSha256(string body, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
    }

    private static VercelWebhookController CreateController(string? secret, string body, string? signature)
    {
        var settings = new Dictionary<string, string?>();
        if (secret != null) settings["VERCEL_WEBHOOK_SECRET"] = secret;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        if (signature != null) httpContext.Request.Headers["X-Vercel-Signature"] = signature;

        return new VercelWebhookController(configuration, NullLogger<VercelWebhookController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    private static int? StatusOf(IActionResult result) => (result as IStatusCodeActionResult)?.StatusCode;

    [Fact]
    public async Task RejectsRequest_WhenSecretIsNotConfigured()
    {
        var controller = CreateController(secret: null, Body, Sign(Body, Secret));

        var result = await controller.ReceiveVercelWebhook();

        StatusOf(result).Should().Be(StatusCodes.Status503ServiceUnavailable);
    }

    [Fact]
    public async Task RejectsRequest_WhenSecretIsEmpty()
    {
        var controller = CreateController(secret: "", Body, Sign(Body, Secret));

        var result = await controller.ReceiveVercelWebhook();

        StatusOf(result).Should().Be(StatusCodes.Status503ServiceUnavailable);
    }

    [Fact]
    public async Task RejectsRequest_WhenSignatureIsMissing()
    {
        var controller = CreateController(Secret, Body, signature: null);

        var result = await controller.ReceiveVercelWebhook();

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task RejectsRequest_WhenSignatureIsInvalid()
    {
        var controller = CreateController(Secret, Body, Sign(Body, "another-secret"));

        var result = await controller.ReceiveVercelWebhook();

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task RejectsRequest_WhenSignatureIsNotHex()
    {
        var controller = CreateController(Secret, Body, "not-a-hex-signature");

        var result = await controller.ReceiveVercelWebhook();

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task RejectsRequest_WhenSignedWithHmacSha256()
    {
        var controller = CreateController(Secret, Body, SignSha256(Body, Secret));

        var result = await controller.ReceiveVercelWebhook();

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AcceptsRequest_WithValidSignature(bool upperCase)
    {
        var signature = Sign(Body, Secret);
        if (upperCase) signature = signature.ToUpperInvariant();
        var controller = CreateController(Secret, Body, signature);

        var result = await controller.ReceiveVercelWebhook();

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task AcceptsSignedPayload_WithoutDeployment()
    {
        const string body = "{\"userId\":\"u1\"}";
        var controller = CreateController(Secret, body, Sign(body, Secret));

        var result = await controller.ReceiveVercelWebhook();

        result.Should().BeOfType<OkObjectResult>();
    }
}

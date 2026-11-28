using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Samaipata.API.Middleware;
using Xunit;

namespace Samaipata.Tests;

public class DemoGuardMiddlewareTests
{
    [Theory]
    [InlineData("POST", "/api/auth/change-password", true)]
    [InlineData("POST", "/API/Auth/Change-Password", true)]
    [InlineData("POST", "/api/usuarios", true)]
    [InlineData("PUT", "/api/usuarios/5", true)]
    [InlineData("DELETE", "/api/usuarios/5", true)]
    [InlineData("GET", "/api/usuarios", false)]
    [InlineData("POST", "/api/auth/login", false)]
    [InlineData("POST", "/api/atractivos", false)]
    [InlineData("GET", "/api/atractivos", false)]
    public void IsBlocked_OnlyAccountChanges(string method, string path, bool expected)
    {
        DemoGuardMiddleware.IsBlocked(method, path).Should().Be(expected);
    }

    [Fact]
    public async Task InvokeAsync_BlockedRequest_Returns403WithoutCallingNext()
    {
        var called = false;
        var middleware = new DemoGuardMiddleware(_ => { called = true; return Task.CompletedTask; });
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/auth/change-password";

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        called.Should().BeFalse();
    }

    [Fact]
    public async Task InvokeAsync_AllowedRequest_CallsNext()
    {
        var called = false;
        var middleware = new DemoGuardMiddleware(_ => { called = true; return Task.CompletedTask; });
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/atractivos";

        await middleware.InvokeAsync(context);

        called.Should().BeTrue();
    }
}

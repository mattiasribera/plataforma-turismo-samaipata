using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Application.Interfaces;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Security;

namespace Samaipata.Tests.Infrastructure;

public sealed class HtmlSanitizerAdapterTests
{
    private static ServiceProvider BuildProvider()
    {
        var configuration = new ConfigurationBuilder().Build();
        return new ServiceCollection()
            .AddSamaipataInfrastructureAdapters(configuration)
            .BuildServiceProvider();
    }

    [Fact]
    public void AddSamaipataInfrastructureAdapters_ResolvesIHtmlSanitizer_AsSingletonGanssAdapter()
    {
        using var provider = BuildProvider();

        var first = provider.GetRequiredService<IHtmlSanitizer>();
        var second = provider.GetRequiredService<IHtmlSanitizer>();

        first.Should().BeOfType<GanssHtmlSanitizer>();
        first.Should().BeSameAs(second);
    }

    [Fact]
    public void Sanitize_StripsScriptAndKeepsSafeMarkup()
    {
        using var provider = BuildProvider();
        var sanitizer = provider.GetRequiredService<IHtmlSanitizer>();

        var result = sanitizer.Sanitize("<p>Hola<script>alert(1)</script></p>");

        result.Should().Be("<p>Hola</p>");
    }
}

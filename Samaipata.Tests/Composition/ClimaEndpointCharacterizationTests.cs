using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Characterizes the anonymous /api/clima routes through the real composition root. Every outgoing HTTP call
/// of the host is answered by a stub (503) so no external weather API is reached; the routes must still
/// answer 200 with the fallback payload, and the weather client must send the configured Accept header.
/// </summary>
public sealed class ClimaEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private static readonly string[] ActualProperties =
    [
        "temperatura", "condicion", "descripcion", "icono", "probabilidadLluvia", "viento", "humedad",
        "sensacionTermica", "ultimaActualizacion", "ciudad",
    ];

    private readonly SamaipataApiFactory _factory;

    public ClimaEndpointCharacterizationTests(SamaipataApiFactory factory) => _factory = factory;

    [Fact]
    public async Task ClimaRoutes_AreAnonymous_UseTheConfiguredClient_AndFallBackWhenUpstreamFails()
    {
        var stub = new RecordingHandler();
        using var host = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("OpenWeatherMap:ApiKey", "test-key");
            builder.ConfigureTestServices(services =>
                services.ConfigureAll<HttpClientFactoryOptions>(options =>
                    options.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = stub)));
        });
        var client = host.CreateClient();

        var actual = await client.GetAsync("/api/clima/samaipata");
        var extendido = await client.GetAsync("/api/clima/extendido");

        actual.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var json = JsonDocument.Parse(await actual.Content.ReadAsStringAsync()))
        {
            json.RootElement.EnumerateObject().Select(p => p.Name).Should().Equal(ActualProperties);
        }

        extendido.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var json = JsonDocument.Parse(await extendido.Content.ReadAsStringAsync()))
        {
            var root = json.RootElement;
            root.EnumerateObject().Select(p => p.Name).Should().Equal("actual", "pronostico3Dias");
            root.GetProperty("actual").EnumerateObject().Select(p => p.Name).Should().Equal(ActualProperties);
            var dia = root.GetProperty("pronostico3Dias").EnumerateArray().First();
            dia.EnumerateObject().Select(p => p.Name).Should().Equal(
                "fecha", "tempMin", "tempMax", "condicion", "icono", "probabilidadLluvia", "diaSemana");
        }

        stub.Requests.Select(r => r.Host).Should().BeEquivalentTo("api.openweathermap.org", "api.open-meteo.com");
        stub.Requests.Should().AllSatisfy(r => r.Accept.Should().Be("application/json"));
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public ConcurrentBag<(string Host, string Accept)> Requests { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri!.Host, request.Headers.Accept.ToString()));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }
    }
}

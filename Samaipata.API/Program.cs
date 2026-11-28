using Samaipata.API.Composition;

// Environment variables from Properties/.env must be loaded before the builder reads configuration.
HostingExtensions.LoadSamaipataEnv();

var builder = WebApplication.CreateBuilder(args);

builder
    .AddSamaipataHosting()
    .AddSamaipataControllers()
    .AddSamaipataCaching()
    .AddSamaipataObservability()
    .AddSamaipataPersistence()
    .AddSamaipataSwagger()
    .AddSamaipataRateLimiting()
    .AddSamaipataServices()
    .AddSamaipataHealthChecks()
    .AddSamaipataAuth()
    .AddSamaipataCors()
    .AddSamaipataApplication()
    .AddSamaipataErrorHandling()
    .EnsureSamaipataDevAuthBypassAllowed();

var app = builder.Build();

app.UseSamaipataEdge();

await app.InitializeSamaipataDatabaseAsync();

app.UseSamaipataPipeline()
   .MapSamaipataEndpoints();

app.Run();

/// <summary>Entry point, public so in-process tests can host the API with WebApplicationFactory.</summary>
public partial class Program { }

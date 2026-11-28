using FluentValidation;
using Samaipata.API.Middleware;
using Samaipata.Application;

namespace Samaipata.API.Composition;

/// <summary>
/// CQRS use-case wiring (delegated to the Application layer plus API-only validators) and global error handling.
/// </summary>
public static class ApplicationExtensions
{
    /// <summary>
    /// Registers the Application layer (MediatR handlers from the API and Application assemblies with the
    /// validation, caching and logging behaviors, Application validators and mapping) and the validators of
    /// the API assembly.
    /// </summary>
    public static WebApplicationBuilder AddSamaipataApplication(this WebApplicationBuilder builder)
    {
        // CQRS: MediatR + pipeline behaviors + Application validators/mapping. The API assembly is passed so its
        // notification handlers (e.g. CarreteraCacheInvalidatedHandler) are registered in the same MediatR call.
        builder.Services.AddSamaipataApplication(typeof(Program).Assembly);

        // Validators for API-only DTOs.
        builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

        return builder;
    }

    /// <summary>Registers the global exception handler and ProblemDetails.</summary>
    public static WebApplicationBuilder AddSamaipataErrorHandling(this WebApplicationBuilder builder)
    {
        // Global Exception Handler
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddProblemDetails();

        return builder;
    }
}

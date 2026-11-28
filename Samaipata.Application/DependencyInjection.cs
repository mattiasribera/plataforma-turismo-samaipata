using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Application.Behaviors;
using Samaipata.Application.Mapping;

namespace Samaipata.Application;

/// <summary>Composition of the Application layer: MediatR, pipeline behaviors, validators and mapping.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers MediatR handlers (from <paramref name="additionalHandlerAssemblies"/> first, then from this
    /// assembly) with the validation, caching and logging behaviors in that order, the FluentValidation
    /// validators of this assembly, and the AutoMapper profiles of this assembly.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="additionalHandlerAssemblies">
    /// Host assemblies that also contain MediatR handlers (for example API-side notification handlers).
    /// MediatR must be configured in a single call, so they are passed in here instead of registered separately.
    /// </param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddSamaipataApplication(
        this IServiceCollection services,
        params Assembly[] additionalHandlerAssemblies)
    {
        var applicationAssembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            foreach (var assembly in additionalHandlerAssemblies)
            {
                cfg.RegisterServicesFromAssembly(assembly);
            }

            cfg.RegisterServicesFromAssembly(applicationAssembly);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(CachingBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        });

        services.AddValidatorsFromAssembly(applicationAssembly);
        services.AddAutoMapper(typeof(ApplicationMappingProfile));

        return services;
    }
}

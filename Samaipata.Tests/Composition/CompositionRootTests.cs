using System.Reflection;
using FluentAssertions;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Guards the DI composition root: every controller, MediatR handler and validator must be
/// constructible from the services that Program.cs registers.
/// </summary>
public sealed class CompositionRootTests : IClassFixture<SamaipataApiFactory>
{
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(Samaipata.Application.Handlers.GetPortalConfigHandler).Assembly;

    private readonly SamaipataApiFactory _factory;

    public CompositionRootTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _ = _factory.Services; // Boots the host so the service collection is captured.
    }

    [Fact]
    public void ServiceCollection_PassesValidateOnBuildAndValidateScopes()
    {
        var services = _factory.CapturedServices;
        services.Should().NotBeNull();

        var build = () =>
        {
            using var provider = services!.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true,
            });
        };

        build.Should().NotThrow();
    }

    public static TheoryData<Type> ControllerTypes()
    {
        var data = new TheoryData<Type>();
        foreach (var type in ApiAssembly.GetTypes()
                     .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(t))
                     .OrderBy(t => t.FullName))
        {
            data.Add(type);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(ControllerTypes))]
    public void Controller_CanBeActivatedFromContainer(Type controllerType)
    {
        using var scope = _factory.Services.CreateScope();

        var controller = ActivatorUtilities.CreateInstance(scope.ServiceProvider, controllerType);

        controller.Should().NotBeNull();
    }

    [Fact]
    public void ControllerDiscovery_FindsAllControllers()
    {
        ControllerTypes().Count.Should().BeGreaterThanOrEqualTo(34);
    }

    [Fact]
    public void EveryRequestHandler_ResolvesFromContainer()
    {
        var handlerServiceTypes = new[] { ApiAssembly, ApplicationAssembly }
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType &&
                        (i.GetGenericTypeDefinition() == typeof(IRequestHandler<,>) ||
                         i.GetGenericTypeDefinition() == typeof(IRequestHandler<>)))
            .Distinct()
            .ToList();

        handlerServiceTypes.Should().NotBeEmpty();

        using var scope = _factory.Services.CreateScope();
        var failures = new List<string>();
        foreach (var serviceType in handlerServiceTypes)
        {
            try
            {
                if (scope.ServiceProvider.GetService(serviceType) is null)
                    failures.Add($"{serviceType}: not registered");
            }
            catch (Exception ex)
            {
                failures.Add($"{serviceType}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        failures.Should().BeEmpty();
    }

    [Fact]
    public void EveryValidator_ResolvesFromContainer()
    {
        var validatorServiceTypes = new[] { ApiAssembly, ApplicationAssembly }
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IValidator<>))
            .Distinct()
            .ToList();

        validatorServiceTypes.Should().NotBeEmpty();

        using var scope = _factory.Services.CreateScope();
        var failures = new List<string>();
        foreach (var serviceType in validatorServiceTypes)
        {
            try
            {
                if (scope.ServiceProvider.GetService(serviceType) is null)
                    failures.Add($"{serviceType}: not registered");
            }
            catch (Exception ex)
            {
                failures.Add($"{serviceType}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        failures.Should().BeEmpty();
    }
}

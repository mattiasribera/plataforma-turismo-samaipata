using Ganss.Xss;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Interfaces;
using Samaipata.Infrastructure.External;
using Samaipata.Infrastructure.Media;
using Samaipata.Infrastructure.Notifications;
using Samaipata.Infrastructure.Security;
using Samaipata.Infrastructure.Services;
using Samaipata.Infrastructure.Translation;

namespace Samaipata.Infrastructure;

/// <summary>Composition of the Infrastructure adapters that implement Application ports.</summary>
public static class DependencyInjection
{
    /// <summary>Registers the infrastructure adapters (security, HTML sanitizer, media, translation, scraping, failed-search recorder, search, offline and dashboard readers, caches, ABC sync status reader, web push).</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// Application configuration; read when options are resolved (<c>VapidDetails</c> section and
    /// <c>VAPID_*</c> overrides).
    /// </param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddSamaipataInfrastructureAdapters(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Translation and external scraping
        services.AddScoped<ITranslationHelperService, TranslationHelperService>();
        services.AddScoped<IGoogleMapsScraperService, GoogleMapsScraperService>();

        // Security
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        // HTML sanitizer: one Ganss.Xss instance (default rules) shared across requests
        services.AddSingleton<HtmlSanitizer>(sp => new HtmlSanitizer());
        services.AddSingleton<Samaipata.Application.Interfaces.IHtmlSanitizer, GanssHtmlSanitizer>();

        // Media (Cloudinary, image/video processing)
        services.AddScoped<IImageProcessingService, ImageProcessingService>();
        services.AddSingleton<ICloudinaryService, CloudinaryService>();
        services.AddScoped<IFileService, CloudinaryFileService>();
        services.AddSingleton<IImageOptimizationService, ImageOptimizationService>();
        services.AddSingleton<IVideoOptimizationService, VideoOptimizationService>();

        // Search recorders (used by the public search): failed searches and searches with results
        services.AddScoped<IBusquedaFallidaService, BusquedaFallidaService>();
        services.AddScoped<IBusquedaRegistroService, BusquedaRegistroService>();

        // Fire-and-forget work in its own DI scope (failed-search recording, road push alerts)
        services.AddSingleton<IBackgroundWork, ScopedBackgroundWork>();

        // Public search query (provider-specific ILIKE)
        services.AddScoped<ISearchReadService, SearchReadService>();
        services.AddScoped<ISearchStatsReadService, SearchStatsReadService>();

        // Offline bundle queries
        services.AddScoped<IOfflineBundleReader, OfflineBundleReader>();

        // Admin dashboard aggregates
        services.AddScoped<IDashboardReadService, DashboardReadService>();

        // Process-local caches
        services.AddSingleton<IEmergencyContactsCache, EmergencyContactsCache>();
        services.AddSingleton<IEstadoCarreteraCache, EstadoCarreteraCache>();
        services.AddSingleton<ICarreteraSummaryCache, CarreteraSummaryCache>();

        // ABC sync worker state (the AbcSyncStatus singleton is registered by the host with the worker)
        services.AddSingleton<IAbcSyncStatusReader, AbcSyncStatusReader>();

        // Web Push notifications
        services.Configure<VapidOptions>(options =>
        {
            configuration.GetSection("VapidDetails").Bind(options);
            // Override with env vars (for Docker/local dev)
            options.Subject = configuration["VAPID_SUBJECT"] ?? options.Subject;
            options.PublicKey = configuration["VAPID_PUBLIC_KEY"] ?? options.PublicKey;
            options.PrivateKey = configuration["VAPID_PRIVATE_KEY"] ?? options.PrivateKey;
        });
        services.AddScoped<IPushNotificationService, PushNotificationService>();

        return services;
    }
}

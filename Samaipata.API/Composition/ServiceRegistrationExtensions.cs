using Samaipata.API.Mapping;
using Samaipata.API.Services;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Interfaces;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.External;
using Samaipata.Infrastructure.Repositories;
using Samaipata.Infrastructure.Services;

namespace Samaipata.API.Composition;

/// <summary>Application services, repositories, external clients and background workers.</summary>
public static class ServiceRegistrationExtensions
{
    /// <summary>
    /// Registers the API services, repositories, unit of work, AutoMapper, media services, HTML sanitizer,
    /// web push, weather and ABC road clients, and the hosted background services.
    /// </summary>
    public static WebApplicationBuilder AddSamaipataServices(this WebApplicationBuilder builder)
    {
        // Register Services
        builder.Services.AddHttpClient("GoogleMapsScraper", client => {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        // Repositories (Divide y Vencerás - Capa de Persistencia)
        builder.Services.AddScoped<IAtractivoRepository, AtractivoRepository>();
        builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        builder.Services.AddScoped<IServicioRepository, ServicioRepository>();
        builder.Services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        builder.Services.AddScoped<IUbicacionRepository, UbicacionRepository>();
        builder.Services.AddScoped<IEtiquetaRepository, EtiquetaRepository>();
        builder.Services.AddScoped<IResenaRepository, ResenaRepository>();
        builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        builder.Services.AddScoped<IPushSubscriptionRepository, PushSubscriptionRepository>();
        builder.Services.AddScoped<IPortalConfigRepository, PortalConfigRepository>();
        builder.Services.AddScoped<IIncidenteRepository, IncidenteRepository>();
        builder.Services.AddScoped<IDataImportRepository, DataImportRepository>();
        builder.Services.AddScoped<IAlertaRepository, AlertaRepository>();
        builder.Services.AddScoped<IPuntoReferenciaRepository, PuntoReferenciaRepository>();
        builder.Services.AddScoped<INoticiaRepository, NoticiaRepository>();
        builder.Services.AddScoped<IItinerarioRepository, ItinerarioRepository>();
        builder.Services.AddScoped<IPlanViajeRepository, PlanViajeRepository>();
        builder.Services.AddScoped<IContactoRepository, ContactoRepository>();
        builder.Services.AddScoped<IRoadSegmentRepository, RoadSegmentRepository>();
        builder.Services.AddScoped<IDatoUtilRepository, DatoUtilRepository>();
        builder.Services.AddScoped<IBusquedaFallidaRepository, BusquedaFallidaRepository>();
        builder.Services.AddScoped<IEstadoCarreteraRepository, EstadoCarreteraRepository>();
        builder.Services.AddScoped<IMetricaVisitaRepository, MetricaVisitaRepository>();
        builder.Services.AddScoped<IAbcCarreteraClient, AbcCarreteraClient>();
        builder.Services.AddHostedService<MigrateBogusReviewsService>();

        // Unit of Work
        builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Audit Service
        builder.Services.AddScoped<IAuditService, AuditService>();

        // AutoMapper (API-only DTO maps; Application maps are registered by AddSamaipataApplication)
        builder.Services.AddAutoMapper(typeof(MappingProfile));

        // Infrastructure adapters behind Application ports
        builder.Services.AddSamaipataInfrastructureAdapters(builder.Configuration);

        // Clima — HttpClient + Service
        builder.Services.AddHttpClient<IClimaService, ClimaService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        });

        // ABC Transitabilidad — HttpClient + Worker
        builder.Services.AddHttpClient("AbcApi", client =>
        {
            client.BaseAddress = new Uri("https://transitabilidad.abc.gob.bo/api/v1/");
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        });

        builder.Services.AddSingleton<Samaipata.Infrastructure.Workers.AbcSyncStatus>();
        builder.Services.AddHostedService<Samaipata.Infrastructure.Workers.AbcSyncWorker>();

        return builder;
    }
}

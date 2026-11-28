namespace Samaipata.Core.Interfaces;

public interface IUnitOfWork
{
    IAtractivoRepository Atractivos { get; }
    IUsuarioRepository Usuarios { get; }
    IServicioRepository Servicios { get; }
    ICategoriaRepository Categorias { get; }
    IUbicacionRepository Ubicaciones { get; }
    IEtiquetaRepository Etiquetas { get; }
    IResenaRepository Resenas { get; }
    IAuditLogRepository AuditLogs { get; }
    IPushSubscriptionRepository PushSubscriptions { get; }
    IPortalConfigRepository PortalConfig { get; }
    INoticiaRepository Noticias { get; }
    IItinerarioRepository Itinerarios { get; }
    IPlanViajeRepository PlanViajes { get; }
    IContactoRepository Contactos { get; }
    IRoadSegmentRepository RoadSegments { get; }
    IDatoUtilRepository DatosUtiles { get; }
    IBusquedaFallidaRepository BusquedasFallidas { get; }
    IEstadoCarreteraRepository EstadoCarretera { get; }
    IMetricaVisitaRepository MetricasVisita { get; }
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

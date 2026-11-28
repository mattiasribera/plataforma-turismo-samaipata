using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public IAtractivoRepository Atractivos { get; }
    public IUsuarioRepository Usuarios { get; }
    public IServicioRepository Servicios { get; }
    public ICategoriaRepository Categorias { get; }
    public IUbicacionRepository Ubicaciones { get; }
    public IEtiquetaRepository Etiquetas { get; }
    public IResenaRepository Resenas { get; }
    public IAuditLogRepository AuditLogs { get; }
    public IPushSubscriptionRepository PushSubscriptions { get; }
    public IPortalConfigRepository PortalConfig { get; }
    public INoticiaRepository Noticias { get; }
    public IItinerarioRepository Itinerarios { get; }
    public IPlanViajeRepository PlanViajes { get; }
    public IContactoRepository Contactos { get; }
    public IRoadSegmentRepository RoadSegments { get; }
    public IDatoUtilRepository DatosUtiles { get; }
    public IBusquedaFallidaRepository BusquedasFallidas { get; }
    public IEstadoCarreteraRepository EstadoCarretera { get; }
    public IMetricaVisitaRepository MetricasVisita { get; }

    public UnitOfWork(
        ApplicationDbContext context,
        IAtractivoRepository atractivoRepository,
        IUsuarioRepository usuarioRepository,
        IServicioRepository servicioRepository,
        ICategoriaRepository categoriaRepository,
        IUbicacionRepository ubicacionRepository,
        IEtiquetaRepository etiquetaRepository,
        IResenaRepository resenaRepository,
        IAuditLogRepository auditLogRepository,
        IPushSubscriptionRepository pushSubscriptionRepository,
        IPortalConfigRepository portalConfigRepository,
        INoticiaRepository noticiaRepository,
        IItinerarioRepository itinerarioRepository,
        IPlanViajeRepository planViajeRepository,
        IContactoRepository contactoRepository,
        IRoadSegmentRepository roadSegmentRepository,
        IDatoUtilRepository datoUtilRepository,
        IBusquedaFallidaRepository busquedaFallidaRepository,
        IEstadoCarreteraRepository estadoCarreteraRepository,
        IMetricaVisitaRepository metricaVisitaRepository)
    {
        _context = context;
        Atractivos = atractivoRepository;
        Usuarios = usuarioRepository;
        Servicios = servicioRepository;
        Categorias = categoriaRepository;
        Ubicaciones = ubicacionRepository;
        Etiquetas = etiquetaRepository;
        Resenas = resenaRepository;
        AuditLogs = auditLogRepository;
        PushSubscriptions = pushSubscriptionRepository;
        PortalConfig = portalConfigRepository;
        Noticias = noticiaRepository;
        Itinerarios = itinerarioRepository;
        PlanViajes = planViajeRepository;
        Contactos = contactoRepository;
        RoadSegments = roadSegmentRepository;
        DatosUtiles = datoUtilRepository;
        BusquedasFallidas = busquedaFallidaRepository;
        EstadoCarretera = estadoCarreteraRepository;
        MetricasVisita = metricaVisitaRepository;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}

using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
namespace Samaipata.Infrastructure;

public class ApplicationDbContext : DbContext
{
    private readonly ICurrentUser _currentUser;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentUser currentUser) : base(options)
    {
        _currentUser = currentUser;
    }

    // DbSets
    public DbSet<Ubicacion> Ubicaciones { get; set; } = null!;
    public DbSet<Categoria> Categorias { get; set; } = null!;
    public DbSet<Etiqueta> Etiquetas { get; set; } = null!;
    public DbSet<Atractivo> Atractivos { get; set; } = null!;
    public DbSet<AtractivoEtiqueta> AtractivoEtiquetas { get; set; } = null!;
    public DbSet<Servicio> Servicios { get; set; } = null!;
    public DbSet<AtractivoImagen> AtractivoImagenes { get; set; } = null!;
    public DbSet<ServicioImagen> ServicioImagenes { get; set; } = null!;
    public DbSet<DatoUtil> DatosUtiles { get; set; } = null!;
    public DbSet<Itinerario> Itinerarios { get; set; } = null!;
    public DbSet<ItinerarioItem> ItinerarioItems { get; set; } = null!;
    public DbSet<Usuario> Usuarios { get; set; } = null!;
    public DbSet<EstadoCarretera> EstadoCarretera { get; set; } = null!;
    public DbSet<BusquedaFallida> BusquedasFallidas { get; set; } = null!;
    public DbSet<BusquedaRegistro> BusquedasRegistradas { get; set; } = null!;
    public DbSet<RutaTramo> RutaTramos { get; set; } = null!;
    public DbSet<RoadSegment> RoadSegments { get; set; } = null!;
    public DbSet<RoadSegmentRevision> RoadSegmentRevisions { get; set; } = null!;
    public DbSet<AlertaLocal> AlertasLocales { get; set; } = null!;
    public DbSet<Traduccion> Traducciones { get; set; } = null!;
    public DbSet<Resena> Resenas { get; set; } = null!;
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;
    public DbSet<PuntoReferenciaAbc> PuntosReferenciaAbc { get; set; } = null!;
    public DbSet<IncidenteCarretera> IncidentesCarretera { get; set; } = null!;
    public DbSet<PortalConfig> PortalConfig { get; set; } = null!;
    public DbSet<PushSubscription> PushSubscriptions { get; set; } = null!;
    public DbSet<PushNotificationLog> PushNotificationLogs { get; set; } = null!;
    public DbSet<Noticia> Noticias { get; set; } = null!;
    public DbSet<PlanViaje> PlanViajes { get; set; } = null!;
    public DbSet<PlanViajeItem> PlanViajeItems { get; set; } = null!;
    public DbSet<Contacto> Contactos { get; set; } = null!;
    public DbSet<MetricaVisita> MetricasVisita { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var isDeletedProperty = Expression.Property(parameter, nameof(BaseEntity.IsDeleted));
                var filter = Expression.Lambda(
                    Expression.Equal(isDeletedProperty, Expression.Constant(false)),
                    parameter
                );
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
            }
        }
    }

    /// <summary>
    /// Audita CreatedAt, UpdatedAt y aplica Soft Delete con cascada
    /// </summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries<BaseEntity>();

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    if (entry.Entity.CreatedBy == null)
                    {
                        entry.Entity.CreatedBy = _currentUser.Email;
                    }
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    if (entry.Entity.IsDeleted)
                    {
                        entry.Entity.DeletedAt = DateTime.UtcNow;
                    }
                    break;

                case EntityState.Deleted:
                    entry.State = EntityState.Modified;
                    entry.Entity.IsDeleted = true;
                    entry.Entity.DeletedAt = DateTime.UtcNow;
                    break;
            }
        }

        CascadeSoftDelete();

        return base.SaveChangesAsync(cancellationToken);
    }

    private void CascadeSoftDelete()
    {
        var deletedAtractivos = ChangeTracker.Entries<Atractivo>()
            .Where(e => e.State == EntityState.Modified && e.Entity.IsDeleted)
            .Select(e => e.Entity.Id)
            .ToList();

        var deletedServicios = ChangeTracker.Entries<Servicio>()
            .Where(e => e.State == EntityState.Modified && e.Entity.IsDeleted)
            .Select(e => e.Entity.Id)
            .ToList();

        var deletedCategorias = ChangeTracker.Entries<Categoria>()
            .Where(e => e.State == EntityState.Modified && e.Entity.IsDeleted)
            .Select(e => e.Entity.Id)
            .ToList();

        var deletedItinerarios = ChangeTracker.Entries<Itinerario>()
            .Where(e => e.State == EntityState.Modified && e.Entity.IsDeleted)
            .Select(e => e.Entity.Id)
            .ToList();

        foreach (var atractivoId in deletedAtractivos)
        {
            foreach (var img in ChangeTracker.Entries<AtractivoImagen>()
                .Where(e => e.Entity.AtractivoId == atractivoId && !e.Entity.IsDeleted))
            {
                img.Entity.IsDeleted = true;
                img.Entity.DeletedAt = DateTime.UtcNow;
                img.State = EntityState.Modified;
            }

            foreach (var rel in ChangeTracker.Entries<AtractivoEtiqueta>()
                .Where(e => e.Entity.AtractivoId == atractivoId && !e.Entity.IsDeleted))
            {
                rel.Entity.IsDeleted = true;
                rel.Entity.DeletedAt = DateTime.UtcNow;
                rel.State = EntityState.Modified;
            }

            foreach (var resena in ChangeTracker.Entries<Resena>()
                .Where(e => e.Entity.AtractivoId == atractivoId && !e.Entity.IsDeleted))
            {
                resena.Entity.IsDeleted = true;
                resena.Entity.DeletedAt = DateTime.UtcNow;
                resena.State = EntityState.Modified;
            }
        }

        foreach (var servicioId in deletedServicios)
        {
            foreach (var img in ChangeTracker.Entries<ServicioImagen>()
                .Where(e => e.Entity.ServicioId == servicioId && !e.Entity.IsDeleted))
            {
                img.Entity.IsDeleted = true;
                img.Entity.DeletedAt = DateTime.UtcNow;
                img.State = EntityState.Modified;
            }
        }


        var deletedPlanViajes = ChangeTracker.Entries<PlanViaje>()
            .Where(e => e.State == EntityState.Modified && e.Entity.IsDeleted)
            .Select(e => e.Entity.Id)
            .ToList();

        foreach (var planViajeId in deletedPlanViajes)
        {
            foreach (var item in ChangeTracker.Entries<PlanViajeItem>()
                .Where(e => e.Entity.PlanViajeId == planViajeId && !e.Entity.IsDeleted))
            {
                item.Entity.IsDeleted = true;
                item.Entity.DeletedAt = DateTime.UtcNow;
                item.State = EntityState.Modified;
            }
        }

        foreach (var itinerarioId in deletedItinerarios)
        {
            foreach (var item in ChangeTracker.Entries<ItinerarioItem>()
                .Where(e => e.Entity.ItinerarioId == itinerarioId && !e.Entity.IsDeleted))
            {
                item.Entity.IsDeleted = true;
                item.Entity.DeletedAt = DateTime.UtcNow;
                item.State = EntityState.Modified;
            }
        }
    }
}
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class IncidenteCarreteraConfiguration : IEntityTypeConfiguration<IncidenteCarretera>
{
    public void Configure(EntityTypeBuilder<IncidenteCarretera> builder)
    {
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Ruta).IsRequired();
        builder.Property(i => i.Tramo).IsRequired();
        builder.Property(i => i.Zona).IsRequired();
        builder.Property(i => i.Latitud).HasColumnType("numeric(10,7)");
        builder.Property(i => i.Longitud).HasColumnType("numeric(10,7)");

        // Ubicacion espacial
        builder.Property(i => i.Ubicacion).HasColumnType("geometry (Point, 4326)");

        // Índices B-tree
        builder.HasIndex(i => i.Ruta).HasDatabaseName("IX_IncidentesCarretera_Ruta");
        builder.HasIndex(i => i.NivelAlerta).HasDatabaseName("IX_IncidentesCarretera_NivelAlerta");
        builder.HasIndex(i => i.Estado).HasDatabaseName("IX_IncidentesCarretera_Estado");
        builder.HasIndex(i => i.Evento).HasDatabaseName("IX_IncidentesCarretera_Evento");
        builder.HasIndex(i => i.FechaIncidente).HasDatabaseName("IX_IncidentesCarretera_FechaIncidente");
        builder.HasIndex(i => i.IdRegistroAbc).IsUnique().HasDatabaseName("IX_IncidentesCarretera_IdRegistroAbc");
        builder.HasIndex(i => i.Zona).HasDatabaseName("IX_IncidentesCarretera_Zona");
        builder.HasIndex(i => i.Ubicacion).HasMethod("gist").HasDatabaseName("IX_IncidentesCarretera_Ubicacion_Spatial");
    }
}

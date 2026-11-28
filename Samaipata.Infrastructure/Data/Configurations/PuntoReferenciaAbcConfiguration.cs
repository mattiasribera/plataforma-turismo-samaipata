using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class PuntoReferenciaAbcConfiguration : IEntityTypeConfiguration<PuntoReferenciaAbc>
{
    public void Configure(EntityTypeBuilder<PuntoReferenciaAbc> builder)
    {
        builder.HasKey(p => p.Id);

        // Ubicacion espacial
        builder.Property(p => p.Ubicacion).HasColumnType("geometry (Point, 4326)");

        // Índices
        builder.HasIndex(p => p.AbcId).IsUnique().HasDatabaseName("IX_PuntosReferenciaAbc_AbcId");
        builder.HasIndex(p => p.Tipo).HasDatabaseName("IX_PuntosReferenciaAbc_Tipo");
        builder.HasIndex(p => p.Vigente).HasDatabaseName("IX_PuntosReferenciaAbc_Vigente");
        builder.HasIndex(p => p.Ruta).HasDatabaseName("IX_PuntosReferenciaAbc_Ruta");
        builder.HasIndex(p => p.Nombre).HasDatabaseName("IX_PuntosReferenciaAbc_Nombre");
        builder.HasIndex(p => p.Ubicacion).HasMethod("gist").HasDatabaseName("IX_PuntosReferenciaAbc_Ubicacion_Spatial");

    }
}

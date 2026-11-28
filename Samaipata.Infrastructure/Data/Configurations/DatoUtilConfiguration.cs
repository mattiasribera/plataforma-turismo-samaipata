using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class DatoUtilConfiguration : IEntityTypeConfiguration<DatoUtil>
{
    public void Configure(EntityTypeBuilder<DatoUtil> builder)
    {
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Categoria).IsRequired().HasMaxLength(50);
        builder.Property(d => d.Titulo).IsRequired().HasMaxLength(100);
        builder.Property(d => d.Valor).HasMaxLength(100);
        builder.Property(d => d.Icono).HasMaxLength(500);
        builder.Property(d => d.Telefono).HasMaxLength(50);

        // Ubicacion espacial
        builder.Property(d => d.Ubicacion).HasColumnType("geometry (Point, 4326)");

        // Índices
        builder.HasIndex(d => d.Categoria).HasDatabaseName("IX_DatosUtiles_Categoria");
        builder.HasIndex(d => d.EsActivo).HasDatabaseName("IX_DatosUtiles_EsActivo");
        builder.HasIndex(d => d.EsEmergencia).HasDatabaseName("IX_DatosUtiles_EsEmergencia");
        builder.HasIndex(d => d.Ubicacion).HasMethod("gist").HasDatabaseName("IX_DatosUtiles_Ubicacion_Spatial");
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class UbicacionConfiguration : IEntityTypeConfiguration<Ubicacion>
{
    public void Configure(EntityTypeBuilder<Ubicacion> builder)
    {
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Nombre).IsRequired().HasMaxLength(200);
        builder.Property(u => u.Slug).IsRequired().HasMaxLength(200);
        builder.HasIndex(u => u.Slug);
        builder.HasIndex(u => u.Nombre).HasDatabaseName("IX_Ubicaciones_Nombre");
        builder.HasIndex(u => u.Latitud).HasDatabaseName("IX_Ubicaciones_Latitud");
        builder.HasIndex(u => u.Longitud).HasDatabaseName("IX_Ubicaciones_Longitud");
    }
}

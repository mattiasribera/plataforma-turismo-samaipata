using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class ServicioConfiguration : IEntityTypeConfiguration<Servicio>
{
    public void Configure(EntityTypeBuilder<Servicio> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Subcategoria).HasMaxLength(50);
        builder.Property(s => s.Nombre).IsRequired().HasMaxLength(200);
        builder.Property(s => s.Slug).IsRequired().HasMaxLength(200);
        builder.Property(s => s.PrecioDesde).HasColumnType("decimal(10,2)");
        builder.Property(s => s.PrecioHasta).HasColumnType("decimal(10,2)");
        builder.Property(s => s.HorarioAtencion).HasMaxLength(100);
        builder.Property(s => s.Direccion).HasMaxLength(200);
        builder.Property(s => s.WhatsApp).HasMaxLength(20);
        builder.Property(s => s.Telefono).HasMaxLength(30);

        builder.HasOne(s => s.Ubicacion)
            .WithMany(u => u.Servicios)
            .HasForeignKey(s => s.UbicacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Categoria)
            .WithMany(c => c.Servicios)
            .HasForeignKey(s => s.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(s => s.Slug).IsUnique();
        builder.HasIndex(s => s.CategoriaId);
        builder.HasIndex(s => new { s.EsActivo, s.EsDestacado });
        builder.HasIndex(s => s.EsActivo);
        builder.HasIndex(s => s.Nombre).HasDatabaseName("IX_Servicios_Nombre");
        builder.HasIndex(s => s.Subcategoria).HasDatabaseName("IX_Servicios_Subcategoria");
    }
}

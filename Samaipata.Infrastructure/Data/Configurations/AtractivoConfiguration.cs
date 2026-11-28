using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class AtractivoConfiguration : IEntityTypeConfiguration<Atractivo>
{
    public void Configure(EntityTypeBuilder<Atractivo> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Nombre).IsRequired().HasMaxLength(200);
        builder.Property(a => a.Slug).IsRequired().HasMaxLength(200);
        builder.Property(a => a.Descripcion).HasMaxLength(500);
        builder.Property(a => a.Dificultad).HasMaxLength(20);
        builder.Property(a => a.MejorEpoca).HasMaxLength(200);
        builder.Property(a => a.PrecioAproximado).HasColumnType("decimal(10,2)");
        builder.Property(a => a.DiasAbiertoJson).HasColumnType("jsonb");
        builder.Property(a => a.EquipamientoRecomendado).HasMaxLength(1000);
        builder.Property(a => a.TelefonoEmergencia).HasMaxLength(30);
        builder.Property(a => a.Acceso).HasMaxLength(200);
        builder.Property(a => a.SeoTitle).HasMaxLength(70);
        builder.Property(a => a.SeoDescription).HasMaxLength(160);
        builder.Property(a => a.Direccion).HasMaxLength(200);
        builder.Property(a => a.WhatsApp).HasMaxLength(20);
        builder.Property(a => a.NotaCierre).HasMaxLength(300);

        builder.HasOne(a => a.Ubicacion)
            .WithMany(u => u.Atractivos)
            .HasForeignKey(a => a.UbicacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Categoria)
            .WithMany(c => c.Atractivos)
            .HasForeignKey(a => a.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.Slug).IsUnique();
        builder.HasIndex(a => a.CategoriaId);
        builder.HasIndex(a => new { a.EsActivo, a.EsDestacado });
        builder.HasIndex(a => a.EsActivo);
        builder.HasIndex(a => a.Nombre).HasDatabaseName("IX_Atractivos_Nombre");
        builder.HasIndex(a => a.EsPatrimonio).HasDatabaseName("IX_Atractivos_EsPatrimonio");
    }
}

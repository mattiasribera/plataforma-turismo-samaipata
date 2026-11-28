using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Nombre).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Slug).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Icono).HasMaxLength(50);
        builder.Property(c => c.Color).HasMaxLength(7);
        builder.Property(c => c.Tipo).IsRequired().HasMaxLength(20);
        builder.HasIndex(c => c.Slug);
        builder.HasIndex(c => c.Nombre).HasDatabaseName("IX_Categorias_Nombre");
        builder.HasIndex(c => c.Tipo).HasDatabaseName("IX_Categorias_Tipo");
        builder.HasIndex(c => c.EsActiva).HasDatabaseName("IX_Categorias_EsActiva");
    }
}

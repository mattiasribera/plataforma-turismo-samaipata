using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class EtiquetaConfiguration : IEntityTypeConfiguration<Etiqueta>
{
    public void Configure(EntityTypeBuilder<Etiqueta> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Slug).IsRequired().HasMaxLength(50);
        builder.HasIndex(e => e.Slug).IsUnique();
        builder.HasIndex(e => e.Nombre).HasDatabaseName("IX_Etiquetas_Nombre");
    }
}

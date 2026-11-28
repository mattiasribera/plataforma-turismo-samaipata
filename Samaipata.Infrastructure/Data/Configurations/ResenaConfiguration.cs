using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class ResenaConfiguration : IEntityTypeConfiguration<Resena>
{
    public void Configure(EntityTypeBuilder<Resena> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.NombreAutor).IsRequired().HasMaxLength(100);
        builder.Property(r => r.PaisOrigen).HasMaxLength(100);
        builder.Property(r => r.Puntuacion).IsRequired();
        builder.Property(r => r.Comentario).IsRequired().HasMaxLength(1000);
        builder.Property(r => r.Idioma).HasMaxLength(5);
        builder.Property(r => r.IpOrigen).HasMaxLength(50);
        builder.HasOne(r => r.Atractivo).WithMany(a => a.Resenas).HasForeignKey(r => r.AtractivoId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => r.Puntuacion).HasDatabaseName("IX_Resenas_Puntuacion");
        builder.HasIndex(r => r.FechaResena).HasDatabaseName("IX_Resenas_FechaResena");
        builder.HasIndex(r => r.EsAprobada).HasDatabaseName("IX_Resenas_EsAprobada");
    }
}

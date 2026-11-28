using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class ItinerarioConfiguration : IEntityTypeConfiguration<Itinerario>
{
    public void Configure(EntityTypeBuilder<Itinerario> builder)
    {
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Titulo).IsRequired().HasMaxLength(200);
        builder.Property(i => i.Slug).IsRequired().HasMaxLength(200);
        builder.Property(i => i.DescripcionCorta).HasMaxLength(500);
        builder.Property(i => i.ImagenPrincipal).HasMaxLength(500);
        builder.Property(i => i.Dificultad).HasMaxLength(20);
        builder.Property(i => i.PresupuestoAproximado).HasColumnType("decimal(10,2)");

        builder.HasIndex(i => i.Slug).IsUnique();
    }
}

public class ItinerarioItemConfiguration : IEntityTypeConfiguration<ItinerarioItem>
{
    public void Configure(EntityTypeBuilder<ItinerarioItem> builder)
    {
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Titulo).IsRequired().HasMaxLength(200);
        builder.Property(i => i.Notas).HasMaxLength(500);

        builder.HasOne(i => i.Itinerario)
            .WithMany(i => i.Items)
            .HasForeignKey(i => i.ItinerarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Atractivo)
            .WithMany()
            .HasForeignKey(i => i.AtractivoId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

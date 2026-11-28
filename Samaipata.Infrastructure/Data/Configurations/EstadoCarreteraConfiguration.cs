using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class EstadoCarreteraConfiguration : IEntityTypeConfiguration<EstadoCarretera>
{
    public void Configure(EntityTypeBuilder<EstadoCarretera> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.MensajeDetalle).HasMaxLength(2000);
        builder.Property(e => e.ActualizadoPor).HasMaxLength(255);
        builder.Property(e => e.OverridePor).HasMaxLength(255);
        builder.Property(e => e.OverrideReason).HasMaxLength(500);
        builder.Property(e => e.OverrideZona).HasMaxLength(100);
        builder.Ignore(e => e.MensajeGeneral);
        builder.Ignore(e => e.OverrideEstaActivo);
    }
}

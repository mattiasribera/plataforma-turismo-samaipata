using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class ServicioImagenConfiguration : IEntityTypeConfiguration<ServicioImagen>
{
    public void Configure(EntityTypeBuilder<ServicioImagen> builder)
    {
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Url).IsRequired().HasMaxLength(500);
        builder.Property(i => i.PublicId).HasMaxLength(200);

        builder.HasOne(i => i.Servicio)
            .WithMany(s => s.Imagenes)
            .HasForeignKey(i => i.ServicioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

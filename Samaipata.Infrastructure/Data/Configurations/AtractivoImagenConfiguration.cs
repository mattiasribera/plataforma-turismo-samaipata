using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class AtractivoImagenConfiguration : IEntityTypeConfiguration<AtractivoImagen>
{
    public void Configure(EntityTypeBuilder<AtractivoImagen> builder)
    {
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Url).IsRequired().HasMaxLength(500);
        builder.Property(i => i.PublicId).HasMaxLength(200);

        builder.HasOne(i => i.Atractivo)
            .WithMany(a => a.Imagenes)
            .HasForeignKey(i => i.AtractivoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

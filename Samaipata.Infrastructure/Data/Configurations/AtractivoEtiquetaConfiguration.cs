using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class AtractivoEtiquetaConfiguration : IEntityTypeConfiguration<AtractivoEtiqueta>
{
    public void Configure(EntityTypeBuilder<AtractivoEtiqueta> builder)
    {
        builder.ToTable("AtractivoEtiquetas");
        builder.HasKey(ae => new { ae.AtractivoId, ae.EtiquetaId });
    }
}

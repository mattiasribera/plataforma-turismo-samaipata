using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

/// <summary>Searches with results (admin analytics): grouped by term, filtered by date.</summary>
public class BusquedaRegistroConfiguration : IEntityTypeConfiguration<BusquedaRegistro>
{
    public void Configure(EntityTypeBuilder<BusquedaRegistro> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Termino).IsRequired().HasMaxLength(BusquedaRegistro.TerminoMaxLength);
        builder.HasIndex(b => b.Termino);
        builder.HasIndex(b => b.CreatedAt);
    }
}

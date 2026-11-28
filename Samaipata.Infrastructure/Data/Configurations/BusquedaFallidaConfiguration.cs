using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class BusquedaFallidaConfiguration : IEntityTypeConfiguration<BusquedaFallida>
{
    public void Configure(EntityTypeBuilder<BusquedaFallida> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Termino).IsRequired().HasMaxLength(200);
        builder.Property(b => b.SessionId).HasMaxLength(50);
        builder.Property(b => b.UserAgent).HasMaxLength(100);
        builder.Property(b => b.IpAddress).HasMaxLength(50);
        builder.Property(b => b.NotasAdmin).HasMaxLength(500);
    }
}

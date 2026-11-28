using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class AlertaLocalConfiguration : IEntityTypeConfiguration<AlertaLocal>
{
    public void Configure(EntityTypeBuilder<AlertaLocal> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Titulo).IsRequired().HasMaxLength(200);
        builder.Property(a => a.Descripcion).IsRequired().HasMaxLength(1000);
        builder.Property(a => a.ZonaAfectada).HasMaxLength(200);
        builder.Property(a => a.CreadaPor).HasMaxLength(100);

        builder.HasIndex(a => a.Tipo).HasDatabaseName("IX_AlertasLocales_Tipo");
        builder.HasIndex(a => a.Severidad).HasDatabaseName("IX_AlertasLocales_Severidad");
        builder.HasIndex(a => a.Activa).HasDatabaseName("IX_AlertasLocales_Activa");
        builder.HasIndex(a => a.ZonaAfectada).HasDatabaseName("IX_AlertasLocales_ZonaAfectada");
        builder.HasIndex(a => a.FechaInicio).HasDatabaseName("IX_AlertasLocales_FechaInicio");
    }
}

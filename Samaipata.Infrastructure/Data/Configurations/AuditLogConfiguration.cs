using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Email).IsRequired().HasMaxLength(255);
        builder.Property(a => a.Accion).IsRequired().HasMaxLength(50);
        builder.Property(a => a.Entidad).IsRequired().HasMaxLength(100);
        builder.Property(a => a.DireccionIp).HasMaxLength(50);
        builder.Property(a => a.Navegador).HasMaxLength(500);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class PlanViajeConfiguration : IEntityTypeConfiguration<PlanViaje>
{
    public void Configure(EntityTypeBuilder<PlanViaje> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.DeviceToken)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(p => p.Email)
            .HasMaxLength(200);

        builder.HasMany(p => p.Items)
            .WithOne(i => i.PlanViaje)
            .HasForeignKey(i => i.PlanViajeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => p.DeviceToken)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false");
    }
}

public class PlanViajeItemConfiguration : IEntityTypeConfiguration<PlanViajeItem>
{
    public void Configure(EntityTypeBuilder<PlanViajeItem> builder)
    {
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Notas)
            .HasMaxLength(1000);

        builder.HasOne(i => i.PlanViaje)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.PlanViajeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(i => new { i.PlanViajeId, i.AtractivoId });
    }
}

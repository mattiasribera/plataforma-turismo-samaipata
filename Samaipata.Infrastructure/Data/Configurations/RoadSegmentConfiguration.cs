using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class RoadSegmentConfiguration : IEntityTypeConfiguration<RoadSegment>
{
    public void Configure(EntityTypeBuilder<RoadSegment> builder)
    {
        builder.ToTable("RoadSegments");
        builder.HasKey(s => s.ZonaId);

        builder.Property(s => s.ZonaId).HasMaxLength(RoadSegment.ZonaIdMaxLength);
        builder.Property(s => s.Label).IsRequired().HasMaxLength(RoadSegment.LabelMaxLength);
        builder.Property(s => s.Geom).IsRequired().HasColumnType("geometry (LineString, 4326)");
        builder.Property(s => s.Version).IsConcurrencyToken();

        builder.HasIndex(s => s.Orden).HasDatabaseName("IX_RoadSegments_Orden");
        builder.HasIndex(s => s.Geom).HasMethod("gist").HasDatabaseName("IX_RoadSegments_Geom_Spatial");
    }
}

public class RoadSegmentRevisionConfiguration : IEntityTypeConfiguration<RoadSegmentRevision>
{
    public void Configure(EntityTypeBuilder<RoadSegmentRevision> builder)
    {
        builder.ToTable("RoadSegmentRevisions");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.ZonaId).IsRequired().HasMaxLength(RoadSegment.ZonaIdMaxLength);
        builder.Property(r => r.Label).IsRequired().HasMaxLength(RoadSegment.LabelMaxLength);
        builder.Property(r => r.Geom).IsRequired().HasColumnType("geometry (LineString, 4326)");

        // History must outlive accidental deletes: a segment with revisions cannot be removed.
        builder.HasOne<RoadSegment>()
            .WithMany()
            .HasForeignKey(r => r.ZonaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.ZonaId, r.Version }).IsUnique()
            .HasDatabaseName("IX_RoadSegmentRevisions_ZonaId_Version");
    }
}

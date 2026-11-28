using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Data.Configurations;

public class NoticiaConfiguration : IEntityTypeConfiguration<Noticia>
{
    public void Configure(EntityTypeBuilder<Noticia> builder)
    {
        builder.HasKey(n => n.Id);

        builder.Property(n => n.Titulo)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(n => n.Slug)
            .IsRequired()
            .HasMaxLength(200);

        builder.HasIndex(n => n.Slug)
            .IsUnique();

        builder.Property(n => n.Resumen)
            .HasMaxLength(500);

        builder.Property(n => n.ContenidoHtml)
            .HasColumnType("text");

        builder.Property(n => n.ImagenPrincipalUrl)
            .HasMaxLength(500);

        builder.Property(n => n.ImagenPrincipalPublicId)
            .HasMaxLength(200);

        builder.Property(n => n.Estado)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(n => n.Estado).HasDatabaseName("IX_Noticias_Estado");
        builder.HasIndex(n => n.CreatedAt).HasDatabaseName("IX_Noticias_CreatedAt");
        builder.HasIndex(n => n.Titulo).HasDatabaseName("IX_Noticias_Titulo");
    }
}

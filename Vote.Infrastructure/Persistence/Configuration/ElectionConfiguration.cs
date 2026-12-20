using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence.Extension;

namespace Vote.Infrastructure.Persistence.Configuration;

public class ElectionConfiguration: IEntityTypeConfiguration<Election>
{
    public void Configure(EntityTypeBuilder<Election> builder)
    {
        builder.ToTable("elections");

        builder.Property(e => e.Title)
            .HasColumnName("title")
            .HasMaxLength(150)
            .IsRequired();
        
        builder.Property(e => e.Slug)
            .HasColumnName("slug")
            .HasMaxLength(50)
            .IsRequired();
        
        builder.Property(e => e.Status)
            .HasColumnName("status")
            .HasMaxLength(50)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(e => e.StartAt)
            .HasColumnName("start_at")
            .IsRequired();
        
        builder.Property(e => e.EndAt)
            .HasColumnName("end_at")
            .IsRequired();

        builder.HasSoftDeleteUniqueIndex(nameof(Election.Slug));
    }
}
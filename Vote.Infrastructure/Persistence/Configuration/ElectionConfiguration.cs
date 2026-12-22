using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vote.Domain.Entities;
using Vote.Domain.ValueObjects;
using Vote.Infrastructure.Persistence.Extension;

namespace Vote.Infrastructure.Persistence.Configuration;

public class ElectionConfiguration: IEntityTypeConfiguration<Election>
{
    private static readonly JsonSerializerOptions PortalSettingsJsonOptions = new();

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

        builder.Property(e => e.PortalSettings)
            .HasColumnName("portal_settings")
            .HasColumnType("json")
            .HasConversion(
                v => JsonSerializer.Serialize(v, PortalSettingsJsonOptions),
                v => JsonSerializer.Deserialize<ElectionPortalSettings>(v, PortalSettingsJsonOptions)
                     ?? new ElectionPortalSettings(),
                new ValueComparer<ElectionPortalSettings>(
                    (a, b) => EqualityComparer<ElectionPortalSettings>.Default.Equals(a, b),
                    v => v.GetHashCode(),
                    v => v))
            .IsRequired();

        builder.HasSoftDeleteUniqueIndex(nameof(Election.Slug));
    }
}
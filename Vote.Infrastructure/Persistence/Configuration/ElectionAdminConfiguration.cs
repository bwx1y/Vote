using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vote.Domain.Entities;

namespace Vote.Infrastructure.Persistence.Configuration;

public class ElectionAdminConfiguration : IEntityTypeConfiguration<ElectionAdmin>
{
    public void Configure(EntityTypeBuilder<ElectionAdmin> builder)
    {
        builder.ToTable("election_admins");

        builder.HasKey(e => new { e.ElectionId, e.AdminId });

        builder.Property(e => e.AssignedAt)
            .HasColumnName("assigned_at")
            .IsRequired();

        builder.Property(e => e.AdminId)
            .HasColumnName("admin_id")
            .IsRequired();

        builder.Property(e => e.ElectionId)
            .HasColumnName("election_id")
            .IsRequired();

        builder.HasOne(e => e.Admin)
            .WithMany(e => e.ListElectionAdmin)
            .HasForeignKey(e => e.AdminId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Election)
            .WithMany(e => e.ListElectionAdmin)
            .HasForeignKey(e => e.ElectionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(e => e.Admin.DeletedAt == null && e.Election.DeletedAt == null);
    }
}
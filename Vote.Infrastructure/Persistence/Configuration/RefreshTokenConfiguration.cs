using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vote.Domain.Entities;

namespace Vote.Infrastructure.Persistence.Configuration;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens", table => table.HasCheckConstraint(
            "ck_refresh_tokens_exactly_one_owner",
            "(admin_id IS NOT NULL AND voter_id IS NULL) OR (admin_id IS NULL AND voter_id IS NOT NULL)"));

        builder.Property(e => e.RevokedAtUtc)
            .IsConcurrencyToken();

        builder.Property(e => e.AdminId)
            .HasColumnName("admin_id")
            .IsRequired(false);

        builder.Property(e => e.VoterId)
            .HasColumnName("voter_id")
            .IsRequired(false);

        // Keep the owner FK intact on deletion; MySQL must allow it to coexist with the CHECK.
        builder.HasOne(e => e.Admin)
            .WithMany()
            .HasForeignKey(e => e.AdminId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.Voter)
            .WithMany()
            .HasForeignKey(e => e.VoterId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasQueryFilter(e =>
            (e.Admin != null && e.Admin.DeletedAt == null) ||
            (e.Voter != null && e.Voter.DeletedAt == null));
    }
}
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vote.Domain.Entities;

namespace Vote.Infrastructure.Persistence.Configuration;

public class VoterConfiguration : IEntityTypeConfiguration<Voter>
{
    public void Configure(EntityTypeBuilder<Voter> builder)
    {
        builder.ToTable("voters");

        builder.Property(e => e.Identifier)
            .HasColumnName("identifier")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(e => e.HashPassword)
            .HasColumnName("hash_password")
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(e => e.FullName)
            .HasColumnName("full_name")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(e => e.GroupLabel)
            .HasColumnName("group_label")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(e => e.HasVoted)
            .HasColumnName("has_voted")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(e => e.ElectionId)
            .HasColumnName("election_id")
            .IsRequired();

        builder.HasOne(e => e.Election)
            .WithMany(e => e.ListVoter)
            .HasForeignKey(e => e.ElectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(e => e.Election.DeletedAt == null);
    }
}
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vote.Domain.Entities;

namespace Vote.Infrastructure.Persistence.Configuration;

public class ElectionVoterConfiguration : IEntityTypeConfiguration<ElectionVoter>
{
    public void Configure(EntityTypeBuilder<ElectionVoter> builder)
    {
        builder.ToTable("election_voters");

        builder.Property(e => e.ElectionId)
            .HasColumnName("election_id")
            .IsRequired();

        builder.Property(e => e.VoterId)
            .HasColumnName("voter_id")
            .IsRequired();

        builder.Property(e => e.HasVoted)
            .HasColumnName("has_voted")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(e => e.VotedAt)
            .HasColumnName("voted_at");

        builder.HasOne(e => e.Election)
            .WithMany()
            .HasForeignKey(e => e.ElectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Voter)
            .WithMany()
            .HasForeignKey(e => e.VoterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.ElectionId, e.VoterId }).IsUnique();
        builder.HasIndex(e => e.HasVoted);

        builder.HasQueryFilter(e => !e.Election.IsDeleted && !e.Voter.IsDeleted);
    }
}

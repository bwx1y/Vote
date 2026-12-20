using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Vote.Infrastructure.Persistence.Configuration;

public class VoteConfiguration: IEntityTypeConfiguration<Domain.Entities.Vote>
{
    public void Configure(EntityTypeBuilder<Domain.Entities.Vote> builder)
    {
        builder.ToTable("votes");
        
        builder.Property(e => e.CandidateId)
            .HasColumnName("candidate_id")
            .IsRequired();
        
        builder.Property(e => e.ElectionId)
            .HasColumnName("election_id")
            .IsRequired();
        
        builder.HasOne(e => e.Candidate)
            .WithMany(e => e.ListVote)
            .HasForeignKey(e => new { e.CandidateId, e.ElectionId })
            .HasPrincipalKey(e => new { e.Id, e.ElectionId })
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasOne(e => e.Election)
            .WithMany(e => e.ListVote)
            .HasForeignKey(e => e.ElectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(e => !e.Candidate.IsDeleted && !e.Election.IsDeleted);
    }
}
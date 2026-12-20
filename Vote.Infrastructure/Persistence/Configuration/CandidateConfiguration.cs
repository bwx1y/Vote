using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence.Extension;

namespace Vote.Infrastructure.Persistence.Configuration;

public class CandidateConfiguration: IEntityTypeConfiguration<Candidate>
{
    public void Configure(EntityTypeBuilder<Candidate> builder)
    {
        builder.ToTable("candidates");
        
        builder.Property(e => e.ElectionId)
            .HasColumnName("election_id")
            .IsRequired();
        
        builder.Property(e => e.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();
        
        builder.Property(e => e.PictureUrl)
            .HasColumnName("picture_url")
            .HasMaxLength(100)
            .IsRequired();
        
        builder.Property(e => e.Description)
            .HasColumnName("description")
            .HasColumnType("text");
        
        builder.HasOne(e => e.Election)
            .WithMany(e => e.ListCandidate)
            .HasForeignKey(e => e.ElectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(e => !e.Election.IsDeleted);

        builder.HasSoftDeleteUniqueIndex(nameof(Candidate.Name));
    }
}
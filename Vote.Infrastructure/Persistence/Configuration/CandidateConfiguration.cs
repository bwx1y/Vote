using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vote.Domain.Entities;

namespace Vote.Infrastructure.Persistence.Configuration;

public class CandidateConfiguration : IEntityTypeConfiguration<Candidate>
{
    public void Configure(EntityTypeBuilder<Candidate> builder)
    {
        builder.ToTable("candidates");

        builder.Property(e => e.ElectionId)
            .HasColumnName("election_id")
            .IsRequired();

        builder.Property(e => e.OrderNumber)
            .HasColumnName("order_number")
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

        builder.ToTable("candidates", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint("ck_candidates_order_number_non_negative", "order_number >= 0");
        });
        
        builder.HasQueryFilter(e => e.Election.DeletedAt == null);
    }
}
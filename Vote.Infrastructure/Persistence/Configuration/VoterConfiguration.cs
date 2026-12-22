using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence.Extension;

namespace Vote.Infrastructure.Persistence.Configuration;

public class VoterConfiguration: IEntityTypeConfiguration<Voter>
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
            .HasMaxLength(150)
            .IsRequired();
        
        builder.Property(e => e.FullName)
            .HasColumnName("full_name")
            .HasMaxLength(150)
            .IsRequired();
        
        builder.Property(e => e.GroupLabel)
            .HasColumnName("group_label")
            .HasMaxLength(150)
            .IsRequired();

        builder.HasSoftDeleteUniqueIndex(nameof(Voter.Identifier));
    }
}
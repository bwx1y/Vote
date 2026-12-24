using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vote.Domain.Entities;
using Vote.Infrastructure.Persistence.Extension;

namespace Vote.Infrastructure.Persistence.Configuration;

public class AdminConfiguration: IEntityTypeConfiguration<Admin>
{
    public void Configure(EntityTypeBuilder<Admin> builder)
    {
        builder.ToTable("admins");
        
        builder.Property(e => e.Username)
            .HasMaxLength(150)
            .HasColumnName("username")
            .IsRequired();
        
        builder.Property(e => e.HashPassword)
            .HasMaxLength(250)
            .HasColumnName("hash_password")
            .IsRequired();
        
        builder.Property(e => e.Role)
            .HasConversion<string>()
            .HasColumnName("role")
            .HasMaxLength(50);

        builder.HasSoftDeleteUniqueIndex(f => new { f.Username });
    }
}
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Vote.Application.Abstraction.Persistence;
using Vote.Domain.Common;
using Vote.Domain.Entities;
using Vote.Domain.ValueObjects;

namespace Vote.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IUnitOfWork
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
        // Let the soft-delete interceptor run before cascading physical deletes.
        ChangeTracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
    }

    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<Election> Elections => Set<Election>();
    public DbSet<ElectionAdmin> ElectionAdmins => Set<ElectionAdmin>();
    public DbSet<ElectionVoter> ElectionVoters => Set<ElectionVoter>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Domain.Entities.Vote> Votes => Set<Domain.Entities.Vote>();
    public DbSet<Voter> Voters => Set<Voter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Ignore<ElectionPortalSettings>();
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.BaseType is not null) continue;
            
            var entity = modelBuilder.Entity(entityType.ClrType);

            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                entity.HasKey(nameof(BaseEntity.Id));
                entity.Property(nameof(BaseEntity.CreatedAt)).IsRequired();
            }
            
            if (entityType.BaseType is null && typeof(SoftDeletableEntity).IsAssignableFrom(entityType.ClrType))
            {
                entity.Property(nameof(SoftDeletableEntity.IsDeleted))
                    .HasDefaultValue(false)
                    .HasColumnName("is_deleted")
                    .IsRequired();

                entity.Property(nameof(SoftDeletableEntity.DeletedAt))
                    .HasColumnName("deleted_at");
                
                entity.HasIndex(nameof(SoftDeletableEntity.IsDeleted));
                
                var existingFilter = entityType.GetQueryFilter();
                var parameter = existingFilter?.Parameters[0] ?? Expression.Parameter(entityType.ClrType, "e");
                var property = Expression.Property(parameter, nameof(SoftDeletableEntity.IsDeleted));
                Expression condition = Expression.Not(property);
                if (existingFilter is not null)
                    condition = Expression.AndAlso(condition, existingFilter.Body);

                entity.HasQueryFilter(Expression.Lambda(condition, parameter));
            }
        }
        
        base.OnModelCreating(modelBuilder);
    }
}
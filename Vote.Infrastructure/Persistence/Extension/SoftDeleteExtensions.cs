using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vote.Domain.Common;

namespace Vote.Infrastructure.Persistence.Extension;

public static class SoftDeleteExtensions
{
    public const string SoftDeleteFilterSql = "deleted_at IS NULL";

    public static IndexBuilder<TEntity> HasSoftDeleteUniqueIndex<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        params string[] propertyNames) where TEntity : SoftDeletableEntity
    {
        return builder.HasIndex(propertyNames)
            .IsUnique()
            .HasFilter(SoftDeleteFilterSql);
    }

    // Opsional: supaya bisa dipanggil pakai lambda e => new { e.ElectionId, e.Name }
    public static IndexBuilder<TEntity> HasSoftDeleteUniqueIndex<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, object?>> indexExpression) where TEntity : SoftDeletableEntity
    {
        return builder.HasIndex(indexExpression)
            .IsUnique()
            .HasFilter(SoftDeleteFilterSql);
    }
}
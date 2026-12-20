using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Vote.Infrastructure.Persistence.Extension;

public static class SoftDeleteExtensions
{
    private const string ActiveFlagColumn = "ActiveFlag";

    public static IndexBuilder HasSoftDeleteUniqueIndex<TEntity>(this EntityTypeBuilder<TEntity> builder, params string[] propertyNames ) where TEntity : class
    {
        builder.Property<bool?>(ActiveFlagColumn)
            .HasComputedColumnSql($"IF(is_deleted = 0, 1, NULL)", stored: true);

        var collum = propertyNames.Append(ActiveFlagColumn).ToArray();
        return builder.HasIndex(collum).IsUnique();
    }
}
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Vote.Domain.Common;

namespace Vote.Infrastructure.Persistence.Interceptor;

public sealed class SoftDeleteInterceptor: SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ConvertToSoftDelete(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = new())
    {
        ConvertToSoftDelete(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void ConvertToSoftDelete(DbContext? context)
    {
        if (context is null) return;
        
        var utcNow = DateTime.UtcNow;

        foreach (var entry in context.ChangeTracker.Entries<SoftDeletableEntity>())
        {
            if (entry.State is not EntityState.Deleted) continue;
            
            entry.State = EntityState.Modified;
            entry.Entity.MarkAsDeleted(utcNow);
        }
    }
}
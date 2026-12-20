namespace Vote.Domain.Common;

public abstract class SoftDeletableEntity: BaseEntity
{
    public bool IsDeleted { get; protected set; } = false;
    public DateTime? DeletedAt { get; protected set; }
    
    public void MarkAsDeleted(DateTime deletedAt)
    {
        IsDeleted = true;
        DeletedAt = deletedAt;
    }

    public void Restore()
    {
        IsDeleted = false;
        DeletedAt = null;
    }
}
namespace Vote.Domain.Common;

public abstract class SoftDeletableEntity : BaseEntity
{
    public DateTime? DeletedAt { get; protected set; }

    public void MarkAsDeleted(DateTime deletedAt)
    {
        DeletedAt = deletedAt;
    }

    public void Restore()
    {
        DeletedAt = null;
    }
}
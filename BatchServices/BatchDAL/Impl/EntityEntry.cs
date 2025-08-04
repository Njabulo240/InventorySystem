namespace InventrySystem.Batch.DAL;

public class EntityEntry<T>
{
    public EntityEntry(T entity)
    {
        Entity = entity;
        DbStatus = DbStatus.Unprocessed;
    }

    public T Entity;
    public DbStatus DbStatus;
}

public enum DbStatus
{
    Unprocessed,
    Duplicate,
    NotFound,
    Deleted,
    Inserted,
    Updated,
}
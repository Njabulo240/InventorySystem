using InventrySystem.Batch.Model;

namespace InventrySystem.Batch.DAL;

public class CategoryCache : RefTableCache
{
    public CategoryCache(string sqlConnection) : base("Categories", sqlConnection)
    {
    }
}

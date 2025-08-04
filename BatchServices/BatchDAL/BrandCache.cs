using InventrySystem.Batch.Model;

namespace InventrySystem.Batch.DAL;

public class BrandCache : RefTableCache
{
    public BrandCache(string sqlConnection) : base("Brands", sqlConnection)
    {
    }
}

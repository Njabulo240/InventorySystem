using InventrySystem.Batch.Model;

namespace InventrySystem.Batch.DAL;

public class SupplierCache : RefTableCache
{
    public SupplierCache(string sqlConnection) : base("Suppliers", sqlConnection)
    {
    }
}

using InventrySystem.Batch.Model;

namespace InventrySystem.Batch.DAL;

public class DeviceInserter : BatchInserter<DeviceInfo>
{
    public DeviceInserter(string sqlConnection) : base("Devices", sqlConnection, primaryKey: "Id", dedupColumn: "SerialNumber")
    {
        RegisterMapping("Name", new ColumnMapper<DeviceInfo>(e => e.Name));
        RegisterMapping("SerialNumber", new ColumnMapper<DeviceInfo>(e => e.SerialNumber));
        RegisterMapping("CategoryId", new ColumnMapper<DeviceInfo>(e => e.CategoryId));
        RegisterMapping("BrandId", new ColumnMapper<DeviceInfo>(e => e.BrandId));
        RegisterMapping("SupplierId", new ColumnMapper<DeviceInfo>(e => e.SupplierId));
        RegisterMapping("IsFaulty", new ColumnMapper<DeviceInfo>(e => e.IsFaulty));
        RegisterMapping("IsAvailable", new ColumnMapper<DeviceInfo>(e => e.IsAvailable));
    }
}

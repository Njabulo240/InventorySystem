using InventrySystem.Batch.Model;

namespace InventrySystem.Batch.DAL;

public class OfficeInserter : BatchInserter<OfficeInfo>
{
    public OfficeInserter(string sqlConnection) : base("Offices", sqlConnection, primaryKey: "Id", dedupColumn: "Name")
    {
        RegisterMapping("Name", new ColumnMapper<OfficeInfo>(e => e.Name));
        RegisterMapping("Location", new ColumnMapper<OfficeInfo>(e => e.Location));
    }
}

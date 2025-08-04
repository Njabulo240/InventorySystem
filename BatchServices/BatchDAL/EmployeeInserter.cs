using InventrySystem.Batch.Model;

namespace InventrySystem.Batch.DAL;

public class EmployeeInserter : BatchInserter<EmployeeInfo>
{
    public EmployeeInserter(string sqlConnection) : base("Employees", sqlConnection, primaryKey: "Id", dedupColumn: "EmployeeNumber")
    {
        RegisterMapping("FirstName", new ColumnMapper<EmployeeInfo>(e => e.FirstName));
        RegisterMapping("LastName", new ColumnMapper<EmployeeInfo>(e => e.LastName));
        RegisterMapping("EmployeeNumber", new ColumnMapper<EmployeeInfo>(e => e.EmployeeNumber));
        RegisterMapping("Position", new ColumnMapper<EmployeeInfo>(e => e.Position));
        RegisterMapping("Email", new ColumnMapper<EmployeeInfo>(e => e.Email));
    }
}

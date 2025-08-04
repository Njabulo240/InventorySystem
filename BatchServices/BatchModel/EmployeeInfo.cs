using TinyCsvParser.Mapping;

namespace InventrySystem.Batch.Model;

public class EmployeeInfo : IEntityInfo
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string EmployeeNumber { get; set; }
    public string Position { get; set; }
    public string Email { get; set; }
}

public class CsvEmployeeMapping : CsvMapping<EmployeeInfo>
{
    public CsvEmployeeMapping()
        : base()
    {
        MapProperty(0, x => x.FirstName);
        MapProperty(1, x => x.LastName);
        MapProperty(2, x => x.EmployeeNumber);
        MapProperty(3, x => x.Position);
        MapProperty(4, x => x.Email);
    }
}

using TinyCsvParser.Mapping;

namespace InventrySystem.Batch.Model;

public class OfficeInfo : IEntityInfo
{
    public string Name { get; set; }
    public string Location { get; set; }
}

public class CsvOfficeMapping : CsvMapping<OfficeInfo>
{
    public CsvOfficeMapping()
        : base()
    {
        MapProperty(0, x => x.Name);
        MapProperty(1, x => x.Location);
    }
}

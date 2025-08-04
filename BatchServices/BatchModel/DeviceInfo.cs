using TinyCsvParser.Mapping;

namespace InventrySystem.Batch.Model;

public class DeviceInfo : IEntityInfo
{
    public string Name { get; set; }
    public string SerialNumber { get; set; }
    public string Category { get; set; } // from/for CSV
    public Guid CategoryId { get; set; } // from/for DB
    public string Brand { get; set; } // from/for CSV
    public Guid BrandId { get; set; } // from/for DB
    public string Supplier { get; set; } // from/for CSV
    public Guid SupplierId { get; set; } // from/for DB
    public bool IsFaulty { get; set; }
    public bool IsAvailable { get; set; }
}

public class CsvDeviceMapping : CsvMapping<DeviceInfo>
{
    public CsvDeviceMapping()
        : base()
    {
        MapProperty(0, x => x.Name);
        MapProperty(1, x => x.SerialNumber);
        MapProperty(2, x => x.Category);
        MapProperty(3, x => x.Brand);
        MapProperty(4, x => x.Supplier);
        MapProperty(5, x => x.IsFaulty);
        MapProperty(6, x => x.IsAvailable);
    }
}

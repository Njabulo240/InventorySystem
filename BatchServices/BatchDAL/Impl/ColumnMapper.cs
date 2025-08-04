using InventrySystem.Batch.Model;

namespace InventrySystem.Batch.DAL;

public class ColumnMapper<T> where T : IEntityInfo
{
    public ColumnMapper(Func<T, object> mapper)
    {
        Mapper = mapper;
    }

    private Func<T, object> Mapper { get; init; }

    public string GetSqlValue(T entity)
    {
        var value = Mapper(entity);
        try
        {
            var flag = (bool)value;
            return flag ? "1" : "0";
        }
        catch
        {
            return value?.ToString();
        }
    }
}
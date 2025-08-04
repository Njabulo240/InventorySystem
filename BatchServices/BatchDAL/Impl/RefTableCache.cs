using Microsoft.Data.SqlClient;
using System.Data;

namespace InventrySystem.Batch.DAL;

public class RefTableCache
{
    public RefTableCache(string table, string sqlConnectionString)
    {
        Table = table;
        SqlConnectionString = sqlConnectionString;
    }

    private string Table { get; init; }
    private string SqlConnectionString { get; init; }

    private Dictionary<string, Guid> Cache = new();

    public void Clear()
    {
        Cache.Clear();
    }

    public async Task<Guid> Get(string name)
    {
        if (Cache.ContainsKey(name)) return Cache[name];

        Guid id = default;
        using (var connection = new SqlConnection(SqlConnectionString))
        {
            await connection.OpenAsync();
            using (var command = new SqlCommand($"SELECT [Id] FROM [{Table}] WHERE [Name] = @name", connection))
            {
                command.Parameters.Add("@name", SqlDbType.NVarChar).Value = name;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        if (id != default) throw new Exception($"Multiple matches found for \"{name}\" in {Table}");
                        id = reader.GetGuid(0);
                    }
                }
            }
        }

        if (id != default)
        {
            Cache.Add(name, id);
            return id;
        }
        else
        {
            throw new Exception($"Missing entry \"{name}\" in {Table}");
        }
    }

}

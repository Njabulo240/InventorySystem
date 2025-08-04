using Microsoft.Data.SqlClient;
using InventrySystem.Batch.Model;
using System.Data;
using System.Text;

namespace InventrySystem.Batch.DAL;

public class BatchInserter<T> where T : IEntityInfo
{
    public BatchInserter(string table, string sqlConnectionString, string primaryKey = "", string dedupColumn = "")
    {
        Table = table;
        SqlConnectionString = sqlConnectionString;
        PrimaryKey = primaryKey;
        DedupColumn = dedupColumn;
    }

    private string Table { get; init; }
    private string SqlConnectionString { get; init; }

    private string PrimaryKey { get; init; }
    private string DedupColumn { get; init; }

    public int ChunkSize { get; set; } = 100;

    public void RegisterMapping(string column, ColumnMapper<T> mapper)
    {
        Mappings[column] = mapper;
    }

    private Dictionary<string, ColumnMapper<T>> Mappings = new();

    private Dictionary<T, EntityEntry<T>> EntityEntries = new();

    public IEnumerable<(T, DbStatus)> Entries
    {
        get => EntityEntries.Values.Where(e => e.DbStatus != DbStatus.Inserted).Select(e => (e.Entity, e.DbStatus));
    }

    public void Add(T entity)
    {
        if (EntityEntries.ContainsKey(entity))
        {
            // the exact same entity has already been added --> nothing to do
            return;
        }
        var entry = new EntityEntry<T>(entity);
        if (DedupColumn.Length > 0)
        {
            // check for in-memory duplicates
            var dedupMapper = Mappings[DedupColumn];
            var col = dedupMapper.GetSqlValue(entity);
            if (EntityEntries.Values.Any(e => dedupMapper.GetSqlValue(e.Entity) == col))
            {
                // an entity was already added with the same dedup value, mark as duplicate immediately
                entry.DbStatus = DbStatus.Duplicate;
            }
        }
        EntityEntries[entity] = entry;
    }

    public async Task Flush()
    {
        // build INSERT part
        var sb = new StringBuilder();
        sb.Append($"INSERT INTO [{Table}](");
        if (PrimaryKey.Length > 0)
        {
            sb.Append($"[{PrimaryKey}],");
        }
        sb.Append(string.Join(",", Mappings.Keys.Select(c => $"[{c}]")));
        sb.Append(") VALUES\n");

        var sqlInsert = sb.ToString();

        // take a copy of items to insert
        var processing = EntityEntries.Values.Where(s => s.DbStatus == DbStatus.Unprocessed).ToList();
        if (processing.Count > 0)
        {
            using (var connection = new SqlConnection(SqlConnectionString))
            {
                await connection.OpenAsync();

                if (DedupColumn.Length > 0)
                {
                    // check for duplicates vs. database
                    await CheckDuplicates(processing, connection);
                    // refresh list of items to process
                    processing = EntityEntries.Values.Where(s => s.DbStatus == DbStatus.Unprocessed).ToList();
                }

                var chunk = new List<EntityEntry<T>>();
                for (var i = 0; i < processing.Count; i++)
                {
                    // append SQL values for this entity
                    var entry = processing[i];
                    chunk.Add(entry);
                    AppendSqlValues(sb, entry.Entity);
                    // check chunk size
                    if (chunk.Count >= ChunkSize)
                    {
                        // chunk size reached: execute SQL
                        await Commit(chunk, sb.ToString(), connection);
                        // reset SQL command
                        sb.Clear();
                        sb.Append(sqlInsert);
                    }
                    else
                    {
                        // prepare for next entity
                        sb.Append(",\n");
                    }
                }

                // last chunk (if any)
                if (chunk.Count > 0)
                {
                    // remove pending ",\n"
                    sb.Length -= 2;
                    await Commit(chunk, sb.ToString(), connection);
                    // clear SQL command
                    sb.Clear();
                }
            }
        }
    }

    private async Task CheckDuplicates(List<EntityEntry<T>> processing, SqlConnection connection)
    {
        var dedupMapper = Mappings[DedupColumn];
        var dups = new HashSet<string>();

        var values = new HashSet<string>();
        for (var i = 0; i < processing.Count; i++)
        {
            var entry = processing[i];
            var value = dedupMapper.GetSqlValue(entry.Entity);
            if (value == null)
            {
                // ignore if NULL
                continue;
            }

            values.Add($"N'{value.Replace("'", "''")}'");
            if (values.Count >= ChunkSize)
            {
                // chunk size reached: execute SQL
                var sqlCommand = $"SELECT [{DedupColumn}] FROM [{Table}] WHERE [{DedupColumn}] IN ({string.Join(",", values)})";
                dups.UnionWith(await Load(sqlCommand, connection));
                // reset
                values.Clear();
            }
        }

        // last chunk
        if (values.Count > 0)
        {
            var sqlCommand = $"SELECT [{DedupColumn}] FROM [{Table}] WHERE [{DedupColumn}] IN ({string.Join(",", values)})";
            dups.UnionWith(await Load(sqlCommand, connection));
            // reset
            values.Clear();
        }

        // mark items that already exist in database
        foreach (var entry in processing.Where(e => dups.Contains(dedupMapper.GetSqlValue(e.Entity).ToLower())))
        {
            entry.DbStatus = DbStatus.Duplicate;
        }
    }

    private async Task<HashSet<string>> Load(string sqlCommand, SqlConnection connection)
    {
        // load dedup values already in DB
        var values = new HashSet<string>();
        using (var transaction = connection.BeginTransaction())
        using (var command = new SqlCommand(sqlCommand, connection, transaction))
        using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                values.Add(reader.GetValue(0).ToString().ToLower());
            }
        }
        return values;
    }

    private async Task Commit(List<EntityEntry<T>> chunk, string sqlCommand, SqlConnection connection)
    {
        // insert items in the current chunk
        using (var transaction = connection.BeginTransaction())
        using (var command = new SqlCommand(sqlCommand, connection, transaction))
        {
            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
        }
        foreach (var entry in chunk)
        {
            entry.DbStatus = DbStatus.Inserted;
        }
        // reset the chunk list
        chunk.Clear();
    }

    private void AppendSqlValues(StringBuilder sb, T entity)
    {
        // add the entity column values for insertion
        sb.Append(PrimaryKey.Length > 0 ? "\t(NEWID()" : "\t(");
        foreach (var mapper in Mappings.Values)
        {
            sb.Append(",");
            var value = mapper.GetSqlValue(entity);
            if (value == null)
            {
                sb.Append("NULL");
            }
            else
            {
                sb.Append("N'");
                sb.Append(value.Replace("'", "''"));
                sb.Append("'");
            }

        }
        sb.Append(")");
    }
}


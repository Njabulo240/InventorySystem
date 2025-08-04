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

    private Dictionary<T, EntityEntry<T>> Pending = new();

    public IEnumerable<T> inserted
    {
        get => Pending.Values.Where(e => e.DbStatus == DbStatus.Inserted).Select(e => e.Entity);
    }

    public IEnumerable<(T, DbStatus)> notInserted
    {
        get => Pending.Values.Where(e => e.DbStatus != DbStatus.Inserted).Select(e => (e.Entity, e.DbStatus));
    }

    public void Add(T entity)
    {
        if (Pending.ContainsKey(entity)) return;
        var entry = new EntityEntry<T>(entity);
        if (DedupColumn.Length > 0)
        {
            var dedupMapper = Mappings[DedupColumn];
            var col = dedupMapper.GetSqlValue(entity);
            if (Pending.Values.Any(e => dedupMapper.GetSqlValue(e.Entity) == col))
            {
                entry.DbStatus = DbStatus.Duplicate;
            }
        }
        Pending[entity] = entry;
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
        var processing = Pending.Values.Where(s => s.DbStatus == DbStatus.Unprocessed).ToList();
        if (processing.Count > 0)
        {
            using (var connection = new SqlConnection(SqlConnectionString))
            {
                await connection.OpenAsync();

                if (DedupColumn.Length > 0)
                {
                    // check for duplicates and refresh list of entities to process
                    await CheckDuplicates(processing, connection);
                    processing = Pending.Values.Where(s => s.DbStatus == DbStatus.Unprocessed).ToList();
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
        var sb = new StringBuilder();

        sb.Append($"SELECT [{DedupColumn}] FROM [{Table}] WHERE [{DedupColumn}] IN (");
        var sqlSelect = sb.ToString();

        var dedupMapper = Mappings[DedupColumn];
        var chunk = new List<EntityEntry<T>>();
        var dups = new HashSet<string>();

        var first = true;
        for (var i = 0; i < processing.Count; i++)
        {
            var entry = processing[i];
            var value = dedupMapper.GetSqlValue(entry.Entity);
            if (value == null) continue;
            chunk.Add(entry);
            if (first)
            {
                first = false;
            }
            else
            {
                sb.Append(",");
            }
            sb.Append("N'");
            sb.Append(value.Replace("'", "''"));
            sb.Append("'");

            if (chunk.Count >= ChunkSize)
            {
                sb.Append(")");

                using (var transaction = connection.BeginTransaction())
                using (var command = new SqlCommand(sb.ToString(), connection, transaction))
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        dups.Add(reader.GetValue(0).ToString());
                    }
                }
                sb.Clear();
                sb.Append(sqlSelect);
                first = true;
                chunk.Clear();
            }
        }

        // last chunk
        if (chunk.Count > 0)
        {
            sb.Append(")");

            using (var transaction = connection.BeginTransaction())
            using (var command = new SqlCommand(sb.ToString(), connection, transaction))
            using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    dups.Add(reader.GetValue(0).ToString().ToLower());
                }
            }

            sb.Clear();
            chunk.Clear();
        }

        foreach (var entry in processing)
        {
            var value = dedupMapper.GetSqlValue(entry.Entity).ToLower();
            if (dups.Contains(value))
            {
                entry.DbStatus = DbStatus.Duplicate;
            }
        }
    }

    private async Task Commit(List<EntityEntry<T>> chunk, string sqlCommand, SqlConnection connection)
    {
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

    }

    private void AppendSqlValues(StringBuilder sb, T entity)
    {
        sb.Append(PrimaryKey.Length > 0 ? "\t(NEWID()" : "\t(");
        foreach (var mapper in Mappings.Values)
        {
            sb.Append(", ");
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


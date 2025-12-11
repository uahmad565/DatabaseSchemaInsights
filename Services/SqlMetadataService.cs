using System.Data.SqlClient;
using DatabaseSchemaInsights.Models;

namespace DatabaseSchemaInsights.Services;

public class SqlMetadataService
{
    private readonly SqlConnection _connection;
    private readonly int _commandTimeout;

    public SqlMetadataService(SqlConnection connection, int commandTimeout)
    {
        _connection = connection;
        _commandTimeout = commandTimeout;
    }

    public async Task<int> CountUserTablesAsync()
    {
        const string totalTablesSql = "SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0";
        using var countCommand = new SqlCommand(totalTablesSql, _connection) { CommandTimeout = _commandTimeout };
        var totalTablesObj = await countCommand.ExecuteScalarAsync();
        return (totalTablesObj as int?) ?? Convert.ToInt32(totalTablesObj);
    }

    public async Task<List<TableRowCount>> GetUserTableRowCountsAsync()
    {
        const string rowCountsSql = @"
SELECT
    s.name AS SchemaName,
    t.name AS TableName,
    ISNULL(SUM(p.rows), 0) AS RowCountValue
FROM sys.tables t
JOIN sys.schemas s ON t.schema_id = s.schema_id
LEFT JOIN sys.partitions p ON t.object_id = p.object_id AND p.index_id IN (0, 1)
WHERE t.is_ms_shipped = 0
GROUP BY s.name, t.name
ORDER BY s.name, t.name;";

        using var rowCountCommand = new SqlCommand(rowCountsSql, _connection) { CommandTimeout = _commandTimeout };
        using var reader = await rowCountCommand.ExecuteReaderAsync();

        var results = new List<TableRowCount>();
        while (await reader.ReadAsync())
        {
            results.Add(new TableRowCount(
                reader.GetString(reader.GetOrdinal("SchemaName")),
                reader.GetString(reader.GetOrdinal("TableName")),
                reader.GetInt64(reader.GetOrdinal("RowCountValue"))));
        }

        return results;
    }

    public async Task<List<TableIdentifier>> GetUserTablesAsync()
    {
        const string sql = @"
SELECT s.name AS SchemaName, t.name AS TableName
FROM sys.tables t
JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name;";

        using var cmd = new SqlCommand(sql, _connection) { CommandTimeout = _commandTimeout };
        using var reader = await cmd.ExecuteReaderAsync();

        var tables = new List<TableIdentifier>();
        while (await reader.ReadAsync())
        {
            tables.Add(new TableIdentifier(
                reader.GetString(reader.GetOrdinal("SchemaName")),
                reader.GetString(reader.GetOrdinal("TableName"))));
        }

        return tables;
    }

    public async Task<Dictionary<TableIdentifier, List<string>>> GetPrimaryKeyColumnsAsync()
    {
        const string sql = @"
SELECT
    s.name AS SchemaName,
    t.name AS TableName,
    c.name AS ColumnName,
    ic.key_ordinal
FROM sys.tables t
JOIN sys.schemas s ON t.schema_id = s.schema_id
JOIN sys.indexes i ON t.object_id = i.object_id AND i.is_primary_key = 1
JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name, ic.key_ordinal;";

        using var cmd = new SqlCommand(sql, _connection) { CommandTimeout = _commandTimeout };
        using var reader = await cmd.ExecuteReaderAsync();

        var map = new Dictionary<TableIdentifier, List<string>>();
        while (await reader.ReadAsync())
        {
            var table = new TableIdentifier(
                reader.GetString(reader.GetOrdinal("SchemaName")),
                reader.GetString(reader.GetOrdinal("TableName")));
            var column = reader.GetString(reader.GetOrdinal("ColumnName"));

            if (!map.TryGetValue(table, out var cols))
            {
                cols = new List<string>();
                map[table] = cols;
            }

            cols.Add(column);
        }

        return map;
    }

    public async Task<Dictionary<TableIdentifier, List<string>>> GetWatermarkColumnsAsync()
    {
        const string sql = @"
SELECT
    s.name AS SchemaName,
    t.name AS TableName,
    c.name AS ColumnName
FROM sys.tables t
JOIN sys.schemas s ON t.schema_id = s.schema_id
JOIN sys.columns c ON t.object_id = c.object_id
WHERE t.is_ms_shipped = 0
  AND (LOWER(c.name) LIKE '%update%' OR LOWER(c.name) LIKE '%create%')
ORDER BY s.name, t.name, c.column_id;";

        using var cmd = new SqlCommand(sql, _connection) { CommandTimeout = _commandTimeout };
        using var reader = await cmd.ExecuteReaderAsync();

        var map = new Dictionary<TableIdentifier, List<string>>();
        while (await reader.ReadAsync())
        {
            var table = new TableIdentifier(
                reader.GetString(reader.GetOrdinal("SchemaName")),
                reader.GetString(reader.GetOrdinal("TableName")));
            var column = reader.GetString(reader.GetOrdinal("ColumnName"));

            if (!map.TryGetValue(table, out var cols))
            {
                cols = new List<string>();
                map[table] = cols;
            }

            cols.Add(column);
        }

        return map;
    }

    public async Task<List<SqlTableInfo>> GetTablesForComparisonAsync()
    {
        const string sql = @"
SELECT 
    TABLE_NAME = t.name,
    TABLE_CATALOG = DB_NAME(),
    TABLE_SCHEMA = s.name,
    TABLE_TYPE = CASE WHEN t.type = 'U' THEN 'TABLE' WHEN t.type = 'V' THEN 'VIEW' END,
    t.object_id,
    t.create_date,
    t.modify_date,
    t.type
FROM sys.tables t
JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE t.type IN ('U', 'V')
  AND t.name NOT LIKE '%appdata%'
  AND t.name NOT LIKE '%test%'
  AND t.name NOT LIKE '%temp%'
  AND t.name NOT LIKE '%tmp%'
UNION
SELECT 
    TABLE_NAME = v.name,
    TABLE_CATALOG = DB_NAME(),
    TABLE_SCHEMA = s.name,
    TABLE_TYPE = 'VIEW',
    v.object_id,
    v.create_date,
    v.modify_date,
    v.type
FROM sys.views v
JOIN sys.schemas s ON v.schema_id = s.schema_id
ORDER BY TABLE_SCHEMA, TABLE_NAME;";

        using var cmd = new SqlCommand(sql, _connection) { CommandTimeout = _commandTimeout };
        using var reader = await cmd.ExecuteReaderAsync();

        var tables = new List<SqlTableInfo>();
        while (await reader.ReadAsync())
        {
            tables.Add(new SqlTableInfo(
                reader.GetString(reader.GetOrdinal("TABLE_SCHEMA")),
                reader.GetString(reader.GetOrdinal("TABLE_NAME")),
                reader.GetString(reader.GetOrdinal("TABLE_TYPE"))));
        }

        return tables;
    }
}


using Snowflake.Data.Client;
using DatabaseSchemaInsights.Infrastructure;
using DatabaseSchemaInsights.Models;

namespace DatabaseSchemaInsights.Services;

public class SnowflakeMetadataService
{
    private readonly string _connectionString;
    private readonly int _commandTimeout;
    private readonly DualLogger _logger;

    public SnowflakeMetadataService(string connectionString, int commandTimeout, DualLogger logger)
    {
        _connectionString = connectionString;
        _commandTimeout = commandTimeout;
        _logger = logger;
    }

    public async Task<List<SnowflakeTableInfo>> GetTablesAsync()
    {
        const string sql = @"
SELECT
    TABLE_CATALOG,
    TABLE_SCHEMA,
    TABLE_NAME,
    TABLE_TYPE,
    COMMENT,
    CREATED,
    LAST_ALTERED
FROM
    INFORMATION_SCHEMA.TABLES
ORDER BY
    TABLE_SCHEMA, TABLE_NAME;";

        var tables = new List<SnowflakeTableInfo>();

        await using var connection = new SnowflakeDbConnection { ConnectionString = _connectionString };
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.CommandTimeout = _commandTimeout;

        await using var reader = await cmd.ExecuteReaderAsync();
        var createdOrdinal = reader.GetOrdinal("CREATED");
        var alteredOrdinal = reader.GetOrdinal("LAST_ALTERED");

        while (await reader.ReadAsync())
        {
            DateTimeOffset? created = null;
            DateTimeOffset? lastAltered = null;

            if (!reader.IsDBNull(createdOrdinal))
            {
                created = reader.GetFieldValue<DateTimeOffset>(createdOrdinal);
            }

            if (!reader.IsDBNull(alteredOrdinal))
            {
                lastAltered = reader.GetFieldValue<DateTimeOffset>(alteredOrdinal);
            }

            tables.Add(new SnowflakeTableInfo(
                reader.GetString(reader.GetOrdinal("TABLE_SCHEMA")),
                reader.GetString(reader.GetOrdinal("TABLE_NAME")),
                reader.GetString(reader.GetOrdinal("TABLE_TYPE")),
                reader.IsDBNull(reader.GetOrdinal("COMMENT")) ? null : reader.GetString(reader.GetOrdinal("COMMENT")),
                created,
                lastAltered));
        }

        _logger.WriteLine($"Snowflake tables loaded: {tables.Count}.");
        return tables;
    }
}


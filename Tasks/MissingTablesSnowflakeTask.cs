using DatabaseSchemaInsights.Infrastructure;
using DatabaseSchemaInsights.Models;
using DatabaseSchemaInsights.Services;

namespace DatabaseSchemaInsights.Tasks;

public class MissingTablesSnowflakeTask
{
    private readonly SqlMetadataService _sql;
    private readonly SnowflakeMetadataService _snowflake;
    private readonly DualLogger _logger;

    public MissingTablesSnowflakeTask(SqlMetadataService sql, SnowflakeMetadataService snowflake, DualLogger logger)
    {
        _sql = sql;
        _snowflake = snowflake;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        _logger.WriteLine("Task 3: Identify SQL tables missing in Snowflake (case-insensitive compare).");

        var sqlTables = await _sql.GetTablesForComparisonAsync();
        if (sqlTables.Count == 0)
        {
            _logger.WriteLine("No SQL user tables were found in the database.");
            return;
        }

        var snowflakeTables = await _snowflake.GetTablesAsync();
        var snowflakeSet = new HashSet<string>(snowflakeTables.Select(t => NormalizeName(t.Schema, t.TableName)));

        var missing = new List<SqlTableInfo>();
        var processed = 0;
        var lastPercent = -1;

        foreach (var table in sqlTables)
        {
            processed++;
            var percent = (int)Math.Round(processed * 100.0 / sqlTables.Count);
            if (percent != lastPercent)
            {
                ProgressReporter.Report(processed, sqlTables.Count, _logger);
                lastPercent = percent;
            }

            if (!snowflakeSet.Contains(NormalizeName(table.Schema, table.TableName)))
            {
                missing.Add(table);
            }
        }

        _logger.WriteLine();

        if (missing.Count == 0)
        {
            _logger.WriteLine("All SQL tables exist in Snowflake (case-insensitive comparison).");
        }
        else
        {
            _logger.WriteLine("\nTables present in SQL but missing in Snowflake:");
            foreach (var table in missing.OrderBy(t => t.Schema).ThenBy(t => t.TableName))
            {
                _logger.WriteLine($"{table.FullName} ({table.TableType})");
            }

            _logger.WriteLine($"\nCompleted. Missing tables: {missing.Count} of {sqlTables.Count} SQL tables compared.");
        }

        _logger.WriteLine();
    }

    private static string NormalizeName(string schema, string table) => $"{schema}.{table}".ToUpperInvariant();
}


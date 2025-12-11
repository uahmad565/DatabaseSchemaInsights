using DatabaseSchemaInsights.Infrastructure;
using DatabaseSchemaInsights.Models;
using DatabaseSchemaInsights.Services;

namespace DatabaseSchemaInsights.Tasks;

public class KeysAndWatermarksTask
{
    private readonly SqlMetadataService _sql;
    private readonly DualLogger _logger;

    public KeysAndWatermarksTask(SqlMetadataService sql, DualLogger logger)
    {
        _sql = sql;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        _logger.WriteLine("Task 2: Identify primary keys and watermark columns (name contains 'update' or 'create').");

        var tables = await _sql.GetUserTablesAsync();
        if (tables.Count == 0)
        {
            _logger.WriteLine("No user tables were found in the database.");
            return;
        }

        var pkColumns = await _sql.GetPrimaryKeyColumnsAsync();
        var watermarkColumns = await _sql.GetWatermarkColumnsAsync();

        var processed = 0;
        var lastPercent = -1;
        var results = new List<string>(tables.Count);

        foreach (var table in tables)
        {
            processed++;
            var percent = (int)Math.Round(processed * 100.0 / tables.Count);
            if (percent != lastPercent)
            {
                ProgressReporter.Report(processed, tables.Count, _logger);
                lastPercent = percent;
            }

            pkColumns.TryGetValue(table, out var keyCols);
            watermarkColumns.TryGetValue(table, out var wmCols);

            var keyText = keyCols is { Count: > 0 } ? string.Join(",", keyCols) : "(no primary key)";
            var watermarkText = wmCols is { Count: > 0 } ? string.Join(",", wmCols) : "(none)";

            results.Add($"{table.FullName,-50} | PK: {keyText,-25} | Watermarks: {watermarkText}");
        }

        _logger.WriteLine();
        _logger.WriteLine("\nTable keys and watermark columns:");
        foreach (var line in results)
        {
            _logger.WriteLine(line);
        }

        _logger.WriteLine($"\nCompleted. Tables processed: {tables.Count}.");
        _logger.WriteLine();
    }
}


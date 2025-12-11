using DatabaseSchemaInsights.Infrastructure;
using DatabaseSchemaInsights.Models;
using DatabaseSchemaInsights.Services;

namespace DatabaseSchemaInsights.Tasks;

public class EmptyTablesTask
{
    private readonly SqlMetadataService _sql;
    private readonly DualLogger _logger;

    public EmptyTablesTask(SqlMetadataService sql, DualLogger logger)
    {
        _sql = sql;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        _logger.WriteLine("Task 1: Identify tables that contain zero rows.");
        _logger.WriteLine("Estimate: scanning all user tables for row counts...\n");

        var totalTables = await _sql.CountUserTablesAsync();
        if (totalTables == 0)
        {
            _logger.WriteLine("No user tables were found in the database.");
            return;
        }

        var emptyTables = new List<TableRowCount>(capacity: totalTables);
        var rowCounts = await _sql.GetUserTableRowCountsAsync();

        var processed = 0;
        var lastPercent = -1;

        foreach (var row in rowCounts)
        {
            processed++;
            if (row.RowCount == 0)
            {
                emptyTables.Add(row);
            }

            var percent = (int)Math.Round(processed * 100.0 / totalTables);
            if (percent != lastPercent)
            {
                ProgressReporter.Report(processed, totalTables, _logger);
                lastPercent = percent;
            }
        }

        _logger.WriteLine();

        if (emptyTables.Count == 0)
        {
            _logger.WriteLine("All user tables contain data.");
        }
        else
        {
            _logger.WriteLine("\nEmpty tables found:");
            foreach (var table in emptyTables)
            {
                _logger.WriteLine($"- {table.FullName}");
            }

            _logger.WriteLine($"\nCompleted. Empty tables: {emptyTables.Count} of {totalTables} scanned.");
        }

        _logger.WriteLine();
    }
}

